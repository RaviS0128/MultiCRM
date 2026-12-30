using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class NotificationsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        var t = Db.Query("SELECT TOP 100 * FROM Notifications WHERE UserId=@u ORDER BY Id DESC", "@u", UserId);
        rpt.DataSource = t;
        rpt.DataBind();
        lblEmpty.Visible = t.Rows.Count == 0;
        btnAll.Visible = t.Rows.Count > 0;
    }

    protected void ItemCmd(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "open") return;
        var id = int.Parse((string)e.CommandArgument);
        var n = Db.Row("SELECT Link FROM Notifications WHERE Id=@i AND UserId=@u", "@i", id, "@u", UserId);
        if (n == null) return;
        Db.Execute("UPDATE Notifications SET IsRead=1 WHERE Id=@i AND UserId=@u", "@i", id, "@u", UserId);
        var link = (string)n["Link"];
        // only links inside this site (relative page names)
        if (link.Length > 0 && link.IndexOf(':') < 0 && !link.StartsWith("/") && !link.StartsWith("\\")) Response.Redirect(link);
        Bind();
    }

    protected void MarkAll(object sender, EventArgs e)
    {
        Db.Execute("UPDATE Notifications SET IsRead=1 WHERE UserId=@u AND IsRead=0", "@u", UserId);
        Response.Redirect("Notifications.aspx");
    }
}
