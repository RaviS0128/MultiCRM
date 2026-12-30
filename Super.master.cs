using System;
using System.Web.Security;
using System.Web.UI;

public partial class SuperMaster : MasterPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        var page = Page as SuperPage;
        if (page != null) litUser.Text = page.SuperName;
    }

    protected void Logout(object sender, EventArgs e)
    {
        FormsAuthentication.SignOut();
        Response.Redirect("~/SuperLogin.aspx");
    }
}
