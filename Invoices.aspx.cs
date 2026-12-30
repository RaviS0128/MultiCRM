using System;

public partial class InvoicesPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("billing");
        if (!IsPostBack) Bind();
    }

    protected void Filter(object sender, EventArgs e) { Bind(); }

    void Bind()
    {
        gv.DataSource = Db.Query("SELECT * FROM (" + Billing.ListSql + ") y WHERE (@s='' OR Status=@s) ORDER BY Id DESC",
            "@a", SeeAll, "@u", UserId, "@s", ddlStatus.SelectedValue);
        gv.DataBind();
    }
}
