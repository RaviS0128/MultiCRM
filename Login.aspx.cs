using System;
using System.Web.UI;

public partial class LoginPage : Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;
        if (Request.QueryString["m"] == "expired")
            lblError.Text = "Access for this company is switched off or has expired. Please contact support.";
        var code = (Request.QueryString["c"] ?? "").Trim();
        if (code.Length > 0 && code.Length <= 20) txtCompany.Text = code.ToUpperInvariant();
    }

    protected void DoLogin(object sender, EventArgs e)
    {
        var email = txtEmail.Text.Trim().ToLowerInvariant();
        var company = Tenancy.FindByCode(txtCompany.Text);
        if (company == null)
        {
            // Same message as a wrong password: do not reveal which company codes exist
            lblError.Text = "Wrong company code, email or password.";
            return;
        }
        Tenancy.Use((int)company["Id"]);

        var u = Db.Row("SELECT * FROM Users WHERE Email=@e AND Active=1", "@e", email);
        if (u != null && u["LockedUntil"] != DBNull.Value && (DateTime)u["LockedUntil"] > DateTime.UtcNow)
        {
            lblError.Text = "Too many failed attempts. Try again after 15 minutes.";
            return;
        }
        if (u == null || !Security.Verify(txtPassword.Text, (string)u["PasswordHash"]))
        {
            if (u != null)
                Db.Execute(@"UPDATE Users SET FailCount = CASE WHEN FailCount>=7 THEN 0 ELSE FailCount+1 END,
                    LockedUntil = CASE WHEN FailCount>=7 THEN DATEADD(MINUTE,15,SYSUTCDATETIME()) ELSE NULL END WHERE Id=@i", "@i", u["Id"]);
            Audit.Log(u == null ? (int?)null : (int)u["Id"], email, "login failed", "user", u == null ? (int?)null : (int)u["Id"], "Wrong password or unknown email");
            lblError.Text = "Wrong company code, email or password.";
            return;
        }
        Db.Execute("UPDATE Users SET FailCount=0, LockedUntil=NULL WHERE Id=@i", "@i", u["Id"]);
        Audit.Log((int)u["Id"], (string)u["Name"], "login", "user", (int)u["Id"], "Signed in");
        Tenancy.SignIn(email, ((int)company["Id"]).ToString());
        Response.Redirect("~/Dashboard.aspx");
    }
}
