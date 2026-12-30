using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;

public partial class PerformancePage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("reports");
        if (IsPostBack) return;
        var today = Today();
        txtFrom.Text = new DateTime(today.Year, today.Month, 1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        txtTo.Text = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Bind();
    }

    DataTable Load()
    {
        DateTime from, to;
        if (!TryDate(txtFrom.Text, out from) || !TryDate(txtTo.Text, out to) || to < from)
        {
            lblError.Text = "Choose a valid period.";
            return null;
        }
        lblError.Text = "";
        // Target only when the whole period is inside one month
        object month = from.Year == to.Year && from.Month == to.Month ? (object)new DateTime(from.Year, from.Month, 1) : null;
        const string created = "DATEADD(MINUTE,330,CreatedAt)>=@f AND DATEADD(MINUTE,330,CreatedAt)<DATEADD(DAY,1,@t)";
        const string wonIn = "DATEADD(MINUTE,330,WonAt)>=@f AND DATEADD(MINUTE,330,WonAt)<DATEADD(DAY,1,@t)";
        var table = Db.Query(@"SELECT u.Id, u.Name,
            ISNULL(r.Received,0) AS Received, ISNULL(r.Lost,0) AS Lost,
            ISNULL(w.WonCount,0) AS WonCount, ISNULL(w.Revenue,0) AS Revenue,
            CASE WHEN r.Received>0 THEN ISNULL(r.WonOfReceived,0)*100.0/r.Received END AS Conversion,
            t.Amount AS Target,
            CASE WHEN t.Amount>0 THEN ISNULL(w.Revenue,0)*100.0/t.Amount END AS Achieved,
            ISNULL(f.OpenCnt,0) AS OpenFollowUps, ISNULL(f.Overdue,0) AS Overdue,
            fr.Hours AS FirstResponse, ISNULL(a.Absent,0) AS Absent
            FROM Users u
            OUTER APPLY (SELECT COUNT(*) AS Received, SUM(CASE WHEN Stage='Lost' THEN 1 ELSE 0 END) AS Lost,
                SUM(CASE WHEN Stage='Won' THEN 1 ELSE 0 END) AS WonOfReceived
                FROM Leads WHERE OwnerId=u.Id AND " + created + @") r
            OUTER APPLY (SELECT COUNT(*) AS WonCount, SUM(Value) AS Revenue FROM Leads
                WHERE OwnerId=u.Id AND Stage='Won' AND " + wonIn + @") w
            LEFT JOIN Targets t ON t.UserId=u.Id AND t.MonthStart=@m
            OUTER APPLY (SELECT COUNT(*) AS OpenCnt, SUM(CASE WHEN fu.DueAt<SYSUTCDATETIME() THEN 1 ELSE 0 END) AS Overdue
                FROM FollowUps fu JOIN Leads l ON l.Id=fu.LeadId WHERE l.OwnerId=u.Id AND fu.Done=0) f
            OUTER APPLY (SELECT AVG(CAST(DATEDIFF(MINUTE, l.CreatedAt, x.T) AS FLOAT))/60.0 AS Hours
                FROM Leads l CROSS APPLY (SELECT MIN(T) AS T FROM (
                    SELECT MIN(CreatedAt) AS T FROM Messages WHERE LeadId=l.Id AND Direction='out' AND Body NOT LIKE '[[]Auto reply]%' AND Body NOT LIKE '[[]AI]%'
                    UNION ALL SELECT MIN(CreatedAt) FROM Notes WHERE LeadId=l.Id) q) x
                WHERE l.OwnerId=u.Id AND x.T IS NOT NULL AND DATEADD(MINUTE,330,l.CreatedAt)>=@f AND DATEADD(MINUTE,330,l.CreatedAt)<DATEADD(DAY,1,@t)) fr
            OUTER APPLY (SELECT SUM(CASE WHEN Status='A' THEN 1.0 WHEN Status='H' THEN 0.5 ELSE 0 END) AS Absent
                FROM Attendance WHERE UserId=u.Id AND WorkDate>=@f AND WorkDate<=@t) a
            WHERE (@a=1 OR u.Id=@u) AND (u.Active=1 OR r.Received>0 OR w.WonCount>0)
            ORDER BY ISNULL(w.Revenue,0) DESC, u.Name",
            "@f", from, "@t", to, "@m", month, "@a", SeeAll, "@u", UserId);
        table.Columns.Add("Rank", typeof(int));
        for (int i = 0; i < table.Rows.Count; i++) table.Rows[i]["Rank"] = i + 1;
        return table;
    }

    void Bind()
    {
        var t = Load();
        if (t == null) return;
        gv.DataSource = t;
        gv.DataBind();
        int received = t.AsEnumerable().Sum(r => (int)r["Received"]);
        int won = t.AsEnumerable().Sum(r => (int)r["WonCount"]);
        decimal revenue = t.AsEnumerable().Sum(r => (decimal)r["Revenue"]);
        double wonOfReceived = t.AsEnumerable().Sum(r => r["Conversion"] == DBNull.Value ? 0.0
            : Convert.ToDouble(r["Conversion"], CultureInfo.InvariantCulture) * (int)r["Received"] / 100.0);
        litLeads.Text = received.ToString();
        litWon.Text = won.ToString();
        litRevenue.Text = "Rs " + revenue.ToString("N0", CultureInfo.InvariantCulture);
        litRate.Text = received > 0 ? (wonOfReceived * 100.0 / received).ToString("0.#", CultureInfo.InvariantCulture) : "-";
    }

    protected void Show(object sender, EventArgs e) { Bind(); }

    static string Csv(object value)
    {
        var s = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    protected void Export(object sender, EventArgs e)
    {
        var t = Load();
        if (t == null) return;
        Audit.Log(this, "export", "performance", null, "Team performance exported to CSV");
        var cols = new[] { "Rank", "Name", "Received", "WonCount", "Lost", "Conversion", "Revenue", "Target", "Achieved", "OpenFollowUps", "Overdue", "FirstResponse", "Absent" };
        var sb = new StringBuilder(string.Join(",", cols) + "\r\n");
        foreach (DataRow r in t.Rows) sb.Append(string.Join(",", cols.Select(c => Csv(r[c]))) + "\r\n");
        Response.Clear();
        Response.ContentType = "text/csv";
        Response.AddHeader("Content-Disposition", "attachment; filename=team-performance.csv");
        Response.BinaryWrite(Encoding.UTF8.GetPreamble());
        Response.Write(sb.ToString());
        Response.End();
    }
}
