using System;

public partial class PaymentsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("billing");
        gv.DataSource = Db.Query(@"SELECT p.*, i.InvoiceNo, i.ClientName FROM Payments p JOIN Invoices i ON i.Id=p.InvoiceId
            JOIN Leads l ON l.Id=i.LeadId WHERE (@a=1 OR l.OwnerId=@u) ORDER BY p.PaidOn DESC, p.Id DESC", "@a", SeeAll, "@u", UserId);
        gv.DataBind();
        var sum = Db.Row(@"SELECT ISNULL(SUM(Paid),0) AS Received, ISNULL(SUM(CASE WHEN Cancelled=0 THEN Balance ELSE 0 END),0) AS Due
            FROM (" + Billing.ListSql + ") y", "@a", SeeAll, "@u", UserId);
        litReceived.Text = ((decimal)sum["Received"]).ToString("N2");
        litDue.Text = ((decimal)sum["Due"]).ToString("N2");
    }
}
