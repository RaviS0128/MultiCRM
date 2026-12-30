using System;
using System.Data;
using System.Web;
using System.Web.Security;
using System.Web.UI;

// Base class for the Super Admin console (platform owner). Company users can never open these pages.
public class SuperPage : Page
{
    DataRow admin;

    protected override void OnInit(EventArgs e)
    {
        var identity = User == null ? null : User.Identity as FormsIdentity;
        if (identity == null || !identity.IsAuthenticated || identity.Ticket.UserData != "super")
            Response.Redirect("~/SuperLogin.aspx", true);
        ViewStateUserKey = "super:" + User.Identity.Name;
        base.OnInit(e);
        admin = Db.Row("SELECT Id,Name,Email FROM SuperAdmins WHERE Email=@e", "@e", User.Identity.Name);
        if (admin == null)
        {
            FormsAuthentication.SignOut();
            Response.Redirect("~/SuperLogin.aspx", true);
        }
    }

    public int SuperId { get { return (int)admin["Id"]; } }
    public string SuperName { get { return (string)admin["Name"]; } }
    public string SuperEmail { get { return (string)admin["Email"]; } }
}
