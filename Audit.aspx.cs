using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class AuditPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequireAdmin();
        if (IsPostBack) return;
        ddlUser.Items.Add(new ListItem("All users", ""));
        foreach (DataRow r in Db.Query("SELECT DISTINCT UserName FROM AuditLog WHERE UserName<>'' ORDER BY UserName").Rows)
            ddlUser.Items.Add((string)r["UserName"]);
        ddlAction.Items.Add(new ListItem("All actions", ""));
        foreach (DataRow r in Db.Query("SELECT DISTINCT Action FROM AuditLog ORDER BY Action").Rows)
            ddlAction.Items.Add((string)r["Action"]);
        Bind();
    }

    void Bind()
    {
        gv.DataSource = Db.Query(@"SELECT TOP 300 * FROM AuditLog
            WHERE (@u='' OR UserName=@u) AND (@a='' OR Action=@a)
            AND (@q='' OR CHARINDEX(@q, Detail + ' ' + Entity) > 0) ORDER BY Id DESC",
            "@u", ddlUser.SelectedValue, "@a", ddlAction.SelectedValue, "@q", txtSearch.Text.Trim());
        gv.DataBind();
    }

    protected void Show(object sender, EventArgs e) { Bind(); }
}
