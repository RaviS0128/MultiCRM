using System;
using System.Data;
using System.Data.SqlClient;

public static class LeadService
{
    public static readonly string[] Stages = { "New", "Contacted", "Qualified", "Proposal Sent", "Negotiation", "Won", "Lost" };

    static string Cut(string s, int max)
    {
        s = (s ?? "").Trim();
        return s.Length > max ? s.Substring(0, max) : s;
    }

    // Every webhook enquiry comes here. One transaction, protected against duplicates.
    public static void Ingest(string source, string externalId, string mid, string body, bool inbound,
        string name, string phone, string email)
    {
        using (var c = Db.Open())
        using (var t = c.BeginTransaction(IsolationLevel.Serializable))
        {
            if (!string.IsNullOrEmpty(mid))
                using (var cmd = Db.Command(c, t, "SELECT COUNT(*) FROM Messages WITH (UPDLOCK) WHERE Mid=@m", "@m", mid))
                    if ((int)cmd.ExecuteScalar() > 0) return;

            object found;
            using (var cmd = Db.Command(c, t, "SELECT Id FROM Leads WITH (UPDLOCK) WHERE Source=@s AND ExternalId=@e",
                "@s", source, "@e", externalId))
                found = cmd.ExecuteScalar();

            int leadId;
            int newLeadOwner = 0;
            string newLeadName = null;
            if (found != null) leadId = (int)found;
            else
            {
                if (!inbound) return; // our own outgoing messages do not create new leads
                // Round robin: agents first, the one who received a lead longest ago
                const string pick = @"DECLARE @o INT = (SELECT TOP 1 Id FROM Users WITH (UPDLOCK) WHERE Active=1
                    ORDER BY CASE WHEN Role='admin' THEN 1 ELSE 0 END, LastAssigned, Id);
                    UPDATE Users SET LastAssigned=SYSUTCDATETIME() WHERE Id=@o;
                    INSERT INTO Leads(Name,Phone,Email,Source,ExternalId,OwnerId) VALUES(@n,@p,@m,@s,@e,@o);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";
                var display = string.IsNullOrWhiteSpace(name)
                    ? source + " user " + externalId.Substring(Math.Max(0, externalId.Length - 4)) : name;
                using (var cmd = Db.Command(c, t, pick, "@n", Cut(display, 200), "@p", Cut(phone, 50),
                    "@m", Cut(email, 200), "@s", source, "@e", externalId))
                    leadId = Convert.ToInt32(cmd.ExecuteScalar());
                newLeadName = Cut(display, 200);
                using (var cmd = Db.Command(c, t, "SELECT ISNULL(OwnerId,0) FROM Leads WHERE Id=@l", "@l", leadId))
                    newLeadOwner = Convert.ToInt32(cmd.ExecuteScalar());
            }

            using (var cmd = Db.Command(c, t, "INSERT INTO Messages(LeadId,Direction,Body,Mid) VALUES(@l,@d,@b,@m)",
                "@l", leadId, "@d", inbound ? "in" : "out", "@b", body, "@m", string.IsNullOrEmpty(mid) ? null : mid))
                cmd.ExecuteNonQuery();

            if (inbound)
                using (var cmd = Db.Command(c, t,
                    "UPDATE Leads SET Unread=Unread+1, LastInbound=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE Id=@l",
                    "@l", leadId))
                    cmd.ExecuteNonQuery();
            t.Commit();

            // Tell the assigned member about the new lead (after commit, never breaks ingestion)
            if (newLeadName != null && newLeadOwner > 0)
                Notifier.Add(newLeadOwner, "newlead", "New " + source + " lead: " + newLeadName, "Lead.aspx?id=" + leadId);
            if (newLeadName != null) AutoReply.Queue(leadId, source, externalId, newLeadName, phone, email);
        }
    }

    public static bool Exists(string mid)
    {
        return (int)Db.Scalar("SELECT COUNT(*) FROM Messages WHERE Mid=@m", "@m", mid) > 0;
    }
}
