using System;

public partial class QuotesPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("billing");
        gv.DataSource = Db.Query(@"SELECT q.Id, q.Status, q.Total, l.Name FROM Quotes q JOIN Leads l ON l.Id=q.LeadId
            WHERE (@a=1 OR l.OwnerId=@u) ORDER BY q.Id DESC", "@a", SeeAll, "@u", UserId);
        gv.DataBind();
    }
}
