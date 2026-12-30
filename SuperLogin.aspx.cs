using System;
using System.Configuration;
using System.Web.UI;

public partial class SuperLoginPage : Page
{
    protected void DoLogin(object sender, EventArgs e)
    {
        var email = txtEmail.Text.Trim().ToLowerInvariant();
        CreateFirstSuperAdmin();
        var u = Db.Row("SELECT * FROM SuperAdmins WHERE Email=@e", "@e", email);
        if (u != null && u["LockedUntil"] != DBNull.Value && (DateTime)u["LockedUntil"] > DateTime.UtcNow)
        {
            lblError.Text = "Too many failed attempts. Try again after 15 minutes.";
            return;
        }
        if (u == null || !Security.Verify(txtPassword.Text, (string)u["PasswordHash"]))
        {
            if (u != null)
                Db.Execute(@"UPDATE SuperAdmins SET FailCount = CASE WHEN FailCount>=7 THEN 0 ELSE FailCount+1 END,
                    LockedUntil = CASE WHEN FailCount>=7 THEN DATEADD(MINUTE,15,SYSUTCDATETIME()) ELSE NULL END WHERE Id=@i", "@i", u["Id"]);
            Tenancy.Log(email, "super login failed", null, "Wrong password or unknown email");
            lblError.Text = "Wrong email or password.";
            return;
        }
        Db.Execute("UPDATE SuperAdmins SET FailCount=0, LockedUntil=NULL WHERE Id=@i", "@i", u["Id"]);
        Tenancy.Log((string)u["Name"], "super login", null, "Signed in");
        Tenancy.SignIn(email, "super");
        Response.Redirect("~/Super.aspx");
    }

    // The first platform admin comes from Web.config (SuperAdminEmail / SuperAdminPassword) while the table is empty
    static void CreateFirstSuperAdmin()
    {
        var email = (ConfigurationManager.AppSettings["SuperAdminEmail"] ?? "").Trim().ToLowerInvariant();
        var password = ConfigurationManager.AppSettings["SuperAdminPassword"] ?? "";
        if (email.Length == 0 || password.Length < 8 || (int)Db.Scalar("SELECT COUNT(*) FROM SuperAdmins") > 0) return;
        Db.Execute("INSERT INTO SuperAdmins(Name,Email,PasswordHash) VALUES('Super Admin',@e,@p)", "@e", email, "@p", Security.Hash(password));
    }
}
