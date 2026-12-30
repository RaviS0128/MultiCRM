using System;
using System.Data;
using System.Text;
using System.Threading;

// In-app notifications (bell) plus optional email alerts
public static class Notifier
{
    static DateTime lastCheck = DateTime.MinValue;
    static readonly object gate = new object();

    static string Cut(string s, int max) { return s.Length > max ? s.Substring(0, max) : s; }

    // Creates a notification for one member and, when enabled, sends an email in the background
    public static void Add(int userId, string kind, string title, string link)
    {
        try
        {
            Db.Execute("INSERT INTO Notifications(UserId,Kind,Title,Link) VALUES(@u,@k,@t,@l)",
                "@u", userId, "@k", kind, "@t", Cut(title, 300), "@l", Cut(link ?? "", 200));
            if (CrmSettings.Get("NotifyEmail", "0") != "1") return;
            var row = Db.Row("SELECT Email FROM Users WHERE Id=@i AND Active=1", "@i", userId);
            if (row == null) return;
            var to = (string)row["Email"];
            var subject = CrmSettings.BusinessName + ": " + title;
            var body = title + "\r\n\r\nOpen the CRM to see the details.";
            var tenant = Tenancy.Current;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    // the background thread has no web request, so it needs the company again (the mail shows the company name)
                    using (tenant.HasValue ? Tenancy.Scope(tenant.Value) : null) Messaging.Email(to, subject, body);
                }
                catch (Exception) { }
            });
        }
        catch (Exception) { }
    }

    // Finds follow-ups that have just become due and notifies the lead owner (or all admins when unassigned).
    // Safe to call often: it runs at most once a minute per application instance, and each follow-up is claimed once.
    public static void CheckDue()
    {
        lock (gate)
        {
            if ((DateTime.UtcNow - lastCheck).TotalSeconds < 60) return;
            lastCheck = DateTime.UtcNow;
        }
        try
        {
            // Each company is checked inside its own scope, so reminders never cross companies
            foreach (DataRow t in Db.Query("SELECT Id FROM Tenants WHERE Active=1").Rows)
                using (Tenancy.Scope((int)t["Id"]))
                    CheckCompany();
        }
        catch (Exception) { }
    }

    static void CheckCompany()
    {
        try
        {
            var due = Db.Query(@"SELECT TOP 200 f.Id, f.Task, f.LeadId, l.Name, l.OwnerId
                FROM FollowUps f JOIN Leads l ON l.Id=f.LeadId
                WHERE f.Done=0 AND f.NotifiedAt IS NULL AND f.DueAt<=SYSUTCDATETIME() ORDER BY f.DueAt");
            foreach (DataRow r in due.Rows)
            {
                // Claim it atomically so two instances never notify twice
                var claimed = Db.Execute("UPDATE FollowUps SET NotifiedAt=SYSUTCDATETIME() WHERE Id=@i AND NotifiedAt IS NULL", "@i", r["Id"]);
                if (claimed == 0) continue;
                var title = "Follow-up due: " + r["Task"] + " (" + r["Name"] + ")";
                var link = "Lead.aspx?id=" + r["LeadId"];
                if (r["OwnerId"] != DBNull.Value) Add((int)r["OwnerId"], "followup", title, link);
                else
                    foreach (DataRow a in Db.Query("SELECT Id FROM Users WHERE Role='admin' AND Active=1").Rows)
                        Add((int)a["Id"], "followup", title, link);
            }
        }
        catch (Exception) { }
    }

    public static int Unread(int userId)
    {
        return (int)Db.Scalar("SELECT COUNT(*) FROM Notifications WHERE UserId=@u AND IsRead=0", "@u", userId);
    }
}
