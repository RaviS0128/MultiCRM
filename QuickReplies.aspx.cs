using System;
using System.Web.UI.WebControls;

public partial class QuickRepliesPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        pnlAdd.Visible = IsAdmin;
        gv.Columns[2].Visible = IsAdmin;
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        gv.DataSource = Db.Query("SELECT * FROM QuickReplies ORDER BY Title");
        gv.DataBind();
    }

    protected void Add(object sender, EventArgs e)
    {
        RequireAdmin();
        if (txtTitle.Text.Trim().Length == 0 || txtBody.Text.Trim().Length == 0) return;
        Db.Execute("INSERT INTO QuickReplies(Title,Body) VALUES(@t,@b)", "@t", txtTitle.Text.Trim(), "@b", txtBody.Text.Trim());
        Response.Redirect("QuickReplies.aspx");
    }

    protected void Remove(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "remove") return;
        RequireAdmin();
        Db.Execute("DELETE FROM QuickReplies WHERE Id=@i", "@i", (int)gv.DataKeys[Convert.ToInt32(e.CommandArgument)].Value);
        Bind();
    }
}
