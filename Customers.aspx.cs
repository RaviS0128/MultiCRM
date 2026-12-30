using System;

public partial class CustomersPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("customers");
        if (!IsPostBack) Bind();
    }

    protected void Search(object sender, EventArgs e) { Bind(); }

    void Bind()
    {
        // Won leads, or leads that have an invoice
        gv.DataSource = Db.Query(@"SELECT l.Id,l.Name,l.Phone,l.Email,
            ISNULL(b.Billed,0) AS Billed, ISNULL(b.Paid,0) AS Paid, ISNULL(b.Billed,0)-ISNULL(b.Paid,0) AS Due
            FROM Leads l OUTER APPLY (SELECT SUM(i.Total) AS Billed, SUM(x.Amount) AS Paid FROM Invoices i
                OUTER APPLY (SELECT SUM(p.Amount) AS Amount FROM Payments p WHERE p.InvoiceId=i.Id) x
                WHERE i.LeadId=l.Id AND i.Cancelled=0) b
            WHERE (@a=1 OR l.OwnerId=@u) AND (l.Stage='Won' OR b.Billed IS NOT NULL)
            AND (@q='' OR CHARINDEX(@q, l.Name + ' ' + l.Phone + ' ' + l.Email) > 0) ORDER BY l.Name",
            "@a", SeeAll, "@u", UserId, "@q", txtSearch.Text.Trim());
        gv.DataBind();
    }
}
