using System;
using System.Web.UI.WebControls;

public partial class ReportsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("reports");
        Fill(gvStage, "SELECT Stage, COUNT(*) AS Leads, SUM(Value) AS [Value] FROM Leads WHERE (@a=1 OR OwnerId=@u) GROUP BY Stage");
        Fill(gvSource, @"SELECT Source, COUNT(*) AS Leads, SUM(CASE WHEN Stage='Won' THEN 1 ELSE 0 END) AS Won
            FROM Leads WHERE (@a=1 OR OwnerId=@u) GROUP BY Source");
        Fill(gvBilling, "SELECT CONVERT(CHAR(7), InvoiceDate, 120) AS [Month], SUM(Total) AS Billed, SUM(Paid) AS Received, SUM(Total-Paid) AS Pending FROM ("
            + Billing.ListSql + ") y WHERE Cancelled=0 GROUP BY CONVERT(CHAR(7), InvoiceDate, 120) ORDER BY 1 DESC");
        Fill(gvTeam, @"SELECT ISNULL(x.Name,'Unassigned') AS Member, COUNT(*) AS Leads,
            SUM(CASE WHEN l.Stage='Won' THEN 1 ELSE 0 END) AS Won,
            SUM(CASE WHEN l.Stage='Won' THEN l.Value ELSE 0 END) AS [Won value]
            FROM Leads l LEFT JOIN Users x ON x.Id=l.OwnerId WHERE (@a=1 OR l.OwnerId=@u) GROUP BY x.Id, x.Name");
    }

    void Fill(GridView grid, string sql)
    {
        grid.DataSource = Db.Query(sql, "@a", SeeAll, "@u", UserId);
        grid.DataBind();
    }
}
