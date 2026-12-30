using System;
using System.Configuration;
using System.Threading;
using System.Web.UI;

public partial class ForgotPasswordPage : Page
{
    protected void Send(object sender, EventArgs e)
    {
        var site = (ConfigurationManager.AppSettings["SiteUrl"] ?? "").Trim().TrimEnd('/');
        if (site.Length == 0 || !(site.StartsWith("https://") || site.StartsWith("http://")))
        {
            lblMessage.Text = "Email reset is not set up. Ask an admin to reset your password from the Team page.";
            return;
        }
        var email = txtEmail.Text.Trim().ToLowerInvariant();
        var company = Tenancy.FindByCode(txtCompany.Text);
        if (company != null) Tenancy.Use((int)company["Id"]);
        var u = company == null || email.Length == 0 ? null : Db.Row("SELECT Id,Name FROM Users WHERE Email=@e AND Active=1", "@e", email);
        if (u != null)
        {
            // at most 3 links per hour for one member
            var recent = (int)Db.Scalar("SELECT COUNT(*) FROM PasswordResets WHERE UserId=@u AND CreatedAt>DATEADD(HOUR,-1,SYSUTCDATETIME())", "@u", u["Id"]);
            if (recent < 3)
            {
                var token = Security.NewToken();
                Db.Execute("INSERT INTO PasswordResets(UserId,TokenHash,ExpiresAt) VALUES(@u,@h,DATEADD(HOUR,1,SYSUTCDATETIME()))",
                    "@u", u["Id"], "@h", Security.Sha256Hex(token));
                var link = site + "/ResetPassword.aspx?c=" + Uri.EscapeDataString(txtCompany.Text.Trim().ToUpperInvariant()) + "&t=" + token;
                var name = (string)u["Name"];
                var business = CrmSettings.BusinessName;
                var tenantId = (int)company["Id"];
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        using (Tenancy.Scope(tenantId))
                        Messaging.Email(email, business + ": reset your password",
                            "Hello " + name + ",\r\n\r\nUse this link to set a new password. It works for one hour and only once:\r\n" + link +
                            "\r\n\r\nIf you did not ask for this, ignore this email.");
                    }
                    catch (Exception) { }
                });
                Audit.Log((int)u["Id"], name, "reset requested", "user", (int)u["Id"], "Password reset link requested");
            }
        }
        // Same answer whether or not the email exists
        lblMessage.Text = "If this email belongs to an active account, a reset link has been sent.";
    }
}
