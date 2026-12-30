using System;
using System.Data;
using System.Globalization;
using System.Web.UI.WebControls;

public partial class TargetsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("reports");
        pnlSet.Visible = IsAdmin;
        if (IsPostBack) return;
        txtMonth.Text = Today().ToString("yyyy-MM", CultureInfo.InvariantCulture);
        foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users WHERE Active=1 ORDER BY Name").Rows)
            ddlUser.Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
        Bind();
    }

    bool TryMonth(out DateTime month)
    {
        return TryDate(txtMonth.Text + "-01", out month);
    }

    void Bind()
    {
        DateTime month;
        if (!TryMonth(out month)) { lblError.Text = "Choose a month."; return; }
        gv.DataSource = Db.Query(@"SELECT u.Name, ISNULL(t.Amount,0) AS Target, ISNULL(w.Achieved,0) AS Achieved,
            CASE WHEN t.Amount>0 THEN ISNULL(w.Achieved,0)*100/t.Amount END AS [Percent],
            ISNULL(t.Deals,0) AS TargetDeals, ISNULL(w.Deals,0) AS Deals
            FROM Users u LEFT JOIN Targets t ON t.UserId=u.Id AND t.MonthStart=@m
            OUTER APPLY (SELECT SUM(Value) AS Achieved, COUNT(*) AS Deals FROM Leads
                WHERE OwnerId=u.Id AND Stage='Won' AND DATEADD(MINUTE,330,WonAt)>=@m
                AND DATEADD(MINUTE,330,WonAt)<DATEADD(MONTH,1,@m)) w
            WHERE (@a=1 OR u.Id=@u) AND (u.Active=1 OR t.UserId IS NOT NULL) ORDER BY u.Name",
            "@m", month, "@a", SeeAll, "@u", UserId);
        gv.DataBind();
    }

    protected void Show(object sender, EventArgs e) { Bind(); }

    protected void Save(object sender, EventArgs e)
    {
        RequireAdmin();
        DateTime month;
        decimal amount;
        int deals;
        if (!TryMonth(out month) || !TryNumber(txtAmount.Text, out amount) || !int.TryParse(txtDeals.Text, out deals) || deals < 0)
        {
            lblError.Text = "Enter a valid month, amount and number of deals.";
            return;
        }
        Db.Execute(@"UPDATE Targets SET Amount=@a, Deals=@d WHERE UserId=@u AND MonthStart=@m;
            IF @@ROWCOUNT=0 INSERT INTO Targets(UserId,MonthStart,Amount,Deals) VALUES(@u,@m,@a,@d);",
            "@u", int.Parse(ddlUser.SelectedValue), "@m", month, "@a", amount, "@d", deals);
        Audit.Log(this, "target", "user", int.Parse(ddlUser.SelectedValue), "Target set: Rs " + amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + ", " + deals + " deals");
        Bind();
    }
}
