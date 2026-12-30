using System;
using System.Data;
using System.Web.UI;

public partial class ResetPasswordPage : Page
{
    DataRow Find()
    {
        var token = Request.QueryString["t"] ?? "";
        if (token.Length != 64) return null;
        var company = Tenancy.FindByCode(Request.QueryString["c"]);
        if (company == null) return null;
        Tenancy.Use((int)company["Id"]);
        return Db.Row(@"SELECT r.Id, r.UserId, u.Name FROM PasswordResets r JOIN Users u ON u.Id=r.UserId
            WHERE r.TokenHash=@h AND r.Used=0 AND r.ExpiresAt>SYSUTCDATETIME() AND u.Active=1", "@h", Security.Sha256Hex(token));
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;
        if (Find() == null)
        {
            pnlForm.Visible = false;
            lblMessage.Text = "This reset link is invalid or has expired. Request a new one from the login page.";
        }
    }

    protected void Save(object sender, EventArgs e)
    {
        var r = Find();
        if (r == null) { pnlForm.Visible = false; lblMessage.Text = "This reset link is invalid or has expired."; return; }
        if (txtNew.Text.Length < 8 || txtNew.Text != txtConfirm.Text) { lblMessage.Text = "Passwords must match and have 8+ characters."; return; }
        // Claim the link first so it works only once
        if (Db.Execute("UPDATE PasswordResets SET Used=1 WHERE Id=@i AND Used=0", "@i", r["Id"]) == 0)
        {
            pnlForm.Visible = false;
            lblMessage.Text = "This reset link was already used.";
            return;
        }
        Db.Execute("UPDATE Users SET PasswordHash=@p, FailCount=0, LockedUntil=NULL WHERE Id=@u", "@p", Security.Hash(txtNew.Text), "@u", r["UserId"]);
        Db.Execute("UPDATE PasswordResets SET Used=1 WHERE UserId=@u", "@u", r["UserId"]);
        Audit.Log((int)r["UserId"], (string)r["Name"], "password reset", "user", (int)r["UserId"], "Password changed using an email link");
        pnlForm.Visible = false;
        lblMessage.Text = "Password changed. You can log in now.";
    }
}
