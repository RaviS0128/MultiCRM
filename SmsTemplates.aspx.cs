using System;
using System.Web.UI.WebControls;

public partial class SmsTemplatesPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequireAdmin();
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        gv.DataSource = Db.Query("SELECT * FROM SmsTemplates ORDER BY Title");
        gv.DataBind();
    }

    protected void Add(object sender, EventArgs e)
    {
        if (txtTitle.Text.Trim().Length == 0 || txtDlt.Text.Trim().Length == 0 || txtBody.Text.Trim().Length == 0) return;
        Db.Execute("INSERT INTO SmsTemplates(Title,DltTemplateId,Body) VALUES(@t,@d,@b)",
            "@t", txtTitle.Text.Trim(), "@d", txtDlt.Text.Trim(), "@b", txtBody.Text.Trim());
        Response.Redirect("SmsTemplates.aspx");
    }

    protected void Remove(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "remove") return;
        Db.Execute("DELETE FROM SmsTemplates WHERE Id=@i", "@i", (int)gv.DataKeys[Convert.ToInt32(e.CommandArgument)].Value);
        Bind();
    }
}
