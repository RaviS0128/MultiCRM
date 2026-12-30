using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

public static class WhatsApp
{
    // Converts a phone number to 91XXXXXXXXXX form; null if invalid
    public static string Normalize(string phone)
    {
        var d = new string((phone ?? "").Where(c => c >= '0' && c <= '9').ToArray());
        if (d.Length == 11 && d[0] == '0') d = d.Substring(1);
        if (d.Length == 10) d = "91" + d;
        return d.Length >= 11 && d.Length <= 15 ? d : null;
    }

    // Used to find a lead by the last 10 digits of the phone
    const string Last10 = "RIGHT(REPLACE(REPLACE(REPLACE(REPLACE(Phone,' ',''),'-',''),'(',''),')',''),10)";

    public static void Inbound(string from, string mid, string text, string name)
    {
        if (!string.IsNullOrEmpty(mid) && LeadService.Exists(mid)) return;
        var tail = from.Length > 10 ? from.Substring(from.Length - 10) : from;
        var word = text.Trim().ToUpperInvariant();
        var body = "[WhatsApp] " + text;
        var lead = Db.Row("SELECT TOP 1 Id FROM Leads WHERE " + Last10 + "=@t ORDER BY UpdatedAt DESC", "@t", tail);
        if (lead == null)
            LeadService.Ingest("whatsapp", from, mid, body, true, name, "+" + from, "");
        else
            Db.Execute(@"INSERT INTO Messages(LeadId,Direction,Body,Mid) VALUES(@l,'in',@b,@m);
                UPDATE Leads SET Unread=Unread+1, UpdatedAt=SYSUTCDATETIME() WHERE Id=@l;",
                "@l", lead["Id"], "@b", body, "@m", string.IsNullOrEmpty(mid) ? null : mid);

        Db.Execute("UPDATE Leads SET WaLastInbound=SYSUTCDATETIME() WHERE " + Last10 + "=@t", "@t", tail);
        if (word == "STOP" || word == "UNSUBSCRIBE" || word == "BAND")
            Db.Execute("UPDATE Leads SET WaOptOut=1 WHERE " + Last10 + "=@t", "@t", tail);
    }

    public static void Status(string mid, string status, string error)
    {
        if (mid.Length == 0) return;
        var map = new Dictionary<string, string> { { "sent", "Sent" }, { "delivered", "Delivered" }, { "read", "Read" }, { "failed", "Failed" } };
        string value;
        if (!map.TryGetValue(status, out value)) return;
        // Do not go back to an older status after Read/Delivered
        Db.Execute(@"UPDATE CampaignRecipients SET Status=@s, Error=@e, UpdatedAt=SYSUTCDATETIME()
            WHERE Mid=@m AND Status<>'Read' AND NOT (Status='Delivered' AND @s='Sent')",
            "@s", value, "@e", error.Length > 500 ? error.Substring(0, 500) : error, "@m", mid);
    }

    // Only opted-in, not opted-out, not Won, each number once. Returns the campaign id (0 = nobody eligible)
    public static int CreateCampaign(IList<int> leadIds, string template, string language, bool useName, int userId, out int count)
    {
        var people = new Dictionary<string, int>();
        foreach (var id in leadIds)
        {
            var l = Db.Row("SELECT Phone FROM Leads WHERE Id=@i AND WaOptIn=1 AND WaOptOut=0 AND Stage<>'Won'", "@i", id);
            if (l == null) continue;
            var phone = Normalize((string)l["Phone"]);
            if (phone != null && !people.ContainsKey(phone)) people.Add(phone, id);
        }
        count = people.Count;
        if (count == 0) return 0;

        using (var c = Db.Open())
        using (var t = c.BeginTransaction())
        {
            int campaign;
            using (var cmd = Db.Command(c, t, @"INSERT INTO Campaigns(TemplateName,Language,UseName,UserId) VALUES(@t,@l,@n,@u);
                SELECT CAST(SCOPE_IDENTITY() AS INT);", "@t", template, "@l", language, "@n", useName, "@u", userId))
                campaign = Convert.ToInt32(cmd.ExecuteScalar());
            foreach (var p in people)
                using (var cmd = Db.Command(c, t, "INSERT INTO CampaignRecipients(CampaignId,LeadId,Phone) VALUES(@c,@l,@p)",
                    "@c", campaign, "@l", p.Value, "@p", p.Key))
                    cmd.ExecuteNonQuery();
            t.Commit();
            return campaign;
        }
    }

    // Only a few messages at a time so the page does not time out
    public static void SendBatch(int campaignId, int size)
    {
        var campaign = Db.Row("SELECT * FROM Campaigns WHERE Id=@i", "@i", campaignId);
        if (campaign == null) return;
        for (int n = 0; n < size; n++)
        {
            // Claim one row as "Sending" so two tabs cannot send it twice
            var r = Db.Row(@"UPDATE TOP (1) CampaignRecipients SET Status='Sending', UpdatedAt=SYSUTCDATETIME()
                OUTPUT inserted.Id, inserted.LeadId, inserted.Phone WHERE CampaignId=@c AND Status='Pending'", "@c", campaignId);
            if (r == null) return;
            var lead = Db.Row("SELECT Name,WaOptOut,Stage FROM Leads WHERE Id=@i", "@i", r["LeadId"]);
            if ((bool)lead["WaOptOut"] || (string)lead["Stage"] == "Won")
            {
                Mark((int)r["Id"], "Skipped", null, "Opted out or Won");
                continue;
            }
            try
            {
                var mid = Meta.SendTemplate((string)r["Phone"], (string)campaign["TemplateName"], (string)campaign["Language"],
                    (bool)campaign["UseName"] ? (string)lead["Name"] : null);
                Mark((int)r["Id"], Meta.DemoMode ? "Demo" : "Accepted", mid, "");
                Db.Execute("INSERT INTO Messages(LeadId,Direction,Body) VALUES(@l,'out',@b)", "@l", r["LeadId"],
                    "@b", "[WhatsApp template: " + campaign["TemplateName"] + "]" + (Meta.DemoMode ? " (demo)" : ""));
            }
            catch (Exception ex)
            {
                Mark((int)r["Id"], "Failed", null, ex.Message);
            }
        }
    }

    static void Mark(int id, string status, string mid, string error)
    {
        Db.Execute("UPDATE CampaignRecipients SET Status=@s, Mid=@m, Error=@e, UpdatedAt=SYSUTCDATETIME() WHERE Id=@i",
            "@s", status, "@m", mid, "@e", error.Length > 500 ? error.Substring(0, 500) : error, "@i", id);
    }
}
