using System;
using System.Collections.Generic;
using System.Data;

public partial class DashboardPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        var seconds = CrmSettings.RefreshSeconds;
        tmr.Enabled = seconds > 0;
        if (seconds > 0) tmr.Interval = seconds * 1000;
        if (!IsPostBack) Bind();
    }

    protected void Refresh(object sender, EventArgs e) { Bind(); }

    DataTable Mine(string sql, params object[] extra)
    {
        var p = new List<object> { "@a", SeeAll, "@u", UserId };
        p.AddRange(extra);
        return Db.Query(sql, p.ToArray());
    }

    void Bind()
    {
        // Start of the day in India, in UTC
        var today = Today();
        var dayStart = today.AddMinutes(-330);
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var s = Mine(@"SELECT
            ISNULL(SUM(CASE WHEN CreatedAt>=@d THEN 1 ELSE 0 END),0) AS NewToday,
            ISNULL(SUM(CASE WHEN Unread>0 THEN 1 ELSE 0 END),0) AS Unread,
            ISNULL(SUM(CASE WHEN Stage NOT IN ('Won','Lost') THEN 1 ELSE 0 END),0) AS OpenLeads,
            ISNULL(SUM(CASE WHEN Stage='Won' THEN 1 ELSE 0 END),0) AS Won
            FROM Leads WHERE (@a=1 OR OwnerId=@u)", "@d", dayStart).Rows[0];
        var overdue = Mine(@"SELECT COUNT(*) FROM FollowUps f JOIN Leads l ON l.Id=f.LeadId
            WHERE f.Done=0 AND f.DueAt<SYSUTCDATETIME() AND (@a=1 OR l.OwnerId=@u)").Rows[0][0];
        var received = (decimal)Mine(@"SELECT ISNULL(SUM(p.Amount),0) FROM Payments p JOIN Invoices i ON i.Id=p.InvoiceId
            JOIN Leads l ON l.Id=i.LeadId WHERE p.PaidOn>=@m AND (@a=1 OR l.OwnerId=@u)", "@m", monthStart).Rows[0][0];
        var due = (decimal)Mine("SELECT ISNULL(SUM(Balance),0) FROM (" + Billing.ListSql + ") y WHERE Cancelled=0").Rows[0][0];

        rptCards.DataSource = new Dictionary<string, string> {
            { "New leads today", s["NewToday"].ToString() }, { "Unread messages", s["Unread"].ToString() },
            { "Open leads", s["OpenLeads"].ToString() }, { "Converted", s["Won"].ToString() },
            { "Overdue follow-up", overdue.ToString() }, { "Received this month", "Rs " + received.ToString("N0") },
            { "Payment due", "Rs " + due.ToString("N0") } };
        rptCards.DataBind();

        var counts = new Dictionary<string, int>();
        int max = 1;
        foreach (DataRow r in Mine("SELECT Stage, COUNT(*) AS N FROM Leads WHERE (@a=1 OR OwnerId=@u) GROUP BY Stage").Rows)
        {
            counts[(string)r["Stage"]] = (int)r["N"];
            max = Math.Max(max, (int)r["N"]);
        }
        var bars = new DataTable();
        bars.Columns.Add("Stage");
        bars.Columns.Add("Total", typeof(int));
        bars.Columns.Add("Percent", typeof(int));
        foreach (var stage in LeadService.Stages)
        {
            int n;
            counts.TryGetValue(stage, out n);
            bars.Rows.Add(stage, n, n * 100 / max);
        }
        rptStages.DataSource = bars;
        rptStages.DataBind();

        gvFollow.DataSource = Mine(@"SELECT TOP 20 f.*, l.Name FROM FollowUps f JOIN Leads l ON l.Id=f.LeadId
            WHERE f.Done=0 AND f.DueAt<@end AND (@a=1 OR l.OwnerId=@u) ORDER BY f.DueAt", "@end", dayStart.AddDays(1));
        gvFollow.DataBind();
        gvNew.DataSource = Mine("SELECT TOP 10 * FROM Leads WHERE (@a=1 OR OwnerId=@u) ORDER BY Id DESC");
        gvNew.DataBind();
    }
}
