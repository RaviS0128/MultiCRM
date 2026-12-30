using System;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Web.UI.WebControls;

public partial class SuperPageMain : SuperPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        var t = Db.Query("SELECT Id,Code,CompanyName,ContactName,Email,Active,ExpiresOn FROM Tenants ORDER BY Id");
        t.Columns.Add("Users", typeof(int));
        t.Columns.Add("Leads", typeof(int));
        t.Columns.Add("Status", typeof(string));
        foreach (DataRow r in t.Rows)
        {
            // counts are read inside each company's own scope
            using (Tenancy.Scope((int)r["Id"]))
            {
                r["Users"] = (int)Db.Scalar("SELECT COUNT(*) FROM Users");
                r["Leads"] = (int)Db.Scalar("SELECT COUNT(*) FROM Leads");
            }
            var expired = r["ExpiresOn"] != DBNull.Value && ((DateTime)r["ExpiresOn"]).Date < DateTime.UtcNow.Date;
            r["Status"] = !(bool)r["Active"] ? "Suspended" : expired ? "Expired" : "Active";
        }
        gv.DataSource = t;
        gv.DataBind();
    }

    static string LoginUrl()
    {
        var site = (ConfigurationManager.AppSettings["SiteUrl"] ?? "").Trim().TrimEnd('/');
        return site.Length > 0 ? site + "/Login.aspx" : "your site address + /Login.aspx";
    }

    void ShowCredentials(string company, string code, string email, string password)
    {
        litCredCompany.Text = company;
        litCredCode.Text = code;
        litCredUrl.Text = LoginUrl();
        litCredEmail.Text = email;
        litCredPassword.Text = password;
        pnlCreds.Visible = true;
    }

    static bool ParseDate(string text, out DateTime? date)
    {
        date = null;
        if ((text ?? "").Trim().Length == 0) return true;
        DateTime d;
        if (!DateTime.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) || d.Year < 2000 || d.Year > 2100) return false;
        date = d;
        return true;
    }

    protected void Add(object sender, EventArgs e)
    {
        var name = txtCompany.Text.Trim();
        var contact = txtContact.Text.Trim();
        var email = txtEmail.Text.Trim().ToLowerInvariant();
        DateTime? expires;
        if (name.Length == 0 || email.IndexOf('@') < 1 || !ParseDate(txtExpires.Text, out expires))
        {
            lblMessage.Text = "Enter the company name, the admin email and a valid date (or leave the date empty).";
            return;
        }
        ParseDate(txtExpires.Text, out expires);
        var code = Tenancy.NewCode(name);
        var password = Tenancy.NewPassword();
        var id = (int)Db.Scalar(@"INSERT INTO Tenants(Code,CompanyName,ContactName,Email,Phone,ExpiresOn) VALUES(@c,@n,@p,@e,@t,@x);
            SELECT CAST(SCOPE_IDENTITY() AS INT);",
            "@c", code, "@n", name, "@p", contact, "@e", email, "@t", txtPhone.Text.Trim(), "@x", expires);
        try
        {
            using (Tenancy.Scope(id))
            {
                CrmSettings.Set("BusinessName", name);
                CrmSettings.Set("InvoicePrefix", "INV-");
                CrmSettings.Set("DefaultTax", "18");
                CrmSettings.Set("RefreshSeconds", "15");
                Db.Execute("INSERT INTO Users(Name,Email,PasswordHash,Role,MustChangePassword) VALUES(@n,@e,@p,'admin',1)",
                    "@n", contact.Length > 0 ? contact : "Admin", "@e", email, "@p", Security.Hash(password));
            }
        }
        catch (Exception)
        {
            // nothing has been given out yet: remove the half-created company
            Db.Execute("DELETE FROM Tenants WHERE Id=@i", "@i", id);
            throw;
        }
        Tenancy.Log(SuperName, "company created", id, name + " (" + code + ")");
        ShowCredentials(name, code, email, password);
        txtCompany.Text = txtContact.Text = txtEmail.Text = txtPhone.Text = txtExpires.Text = "";
        lblMessage.Text = "";
        Bind();
    }

    protected void RowCmd(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "edit") return;
        var id = (int)gv.DataKeys[Convert.ToInt32(e.CommandArgument)].Value;
        var t = Db.Row("SELECT * FROM Tenants WHERE Id=@i", "@i", id);
        if (t == null) return;
        hfId.Value = id.ToString(CultureInfo.InvariantCulture);
        litEditName.Text = (string)t["CompanyName"] + " (" + (string)t["Code"] + ")";
        chkActive.Checked = (bool)t["Active"];
        txtEditExpires.Text = t["ExpiresOn"] == DBNull.Value ? "" : ((DateTime)t["ExpiresOn"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        txtNotes.Text = (string)t["Notes"];
        pnlEdit.Visible = true;
        pnlCreds.Visible = false;
    }

    int EditId()
    {
        int id;
        if (!int.TryParse(hfId.Value, out id)) throw new System.Web.HttpException(400, "No company selected");
        return id;
    }

    protected void SaveEdit(object sender, EventArgs e)
    {
        var id = EditId();
        DateTime? expires;
        if (!ParseDate(txtEditExpires.Text, out expires)) { lblMessage.Text = "Enter a valid date."; return; }
        Db.Execute("UPDATE Tenants SET Active=@a, ExpiresOn=@x, Notes=@n WHERE Id=@i",
            "@a", chkActive.Checked, "@x", expires, "@n", txtNotes.Text.Trim(), "@i", id);
        Tenancy.Log(SuperName, "company updated", id, (chkActive.Checked ? "Active" : "Suspended") + ", until " + (expires.HasValue ? expires.Value.ToString("yyyy-MM-dd") : "no end date"));
        pnlEdit.Visible = false;
        lblMessage.Text = "Saved.";
        Bind();
    }

    protected void CloseEdit(object sender, EventArgs e) { pnlEdit.Visible = false; }

    // Gives the company a new temporary password for its first admin (creates the admin when there is none)
    protected void ResetAdmin(object sender, EventArgs e)
    {
        var id = EditId();
        var t = Db.Row("SELECT * FROM Tenants WHERE Id=@i", "@i", id);
        if (t == null) return;
        var password = Tenancy.NewPassword();
        string email;
        using (Tenancy.Scope(id))
        {
            var admin = Db.Row("SELECT TOP 1 Id,Email FROM Users WHERE Role='admin' ORDER BY Active DESC, Id");
            if (admin != null)
            {
                email = (string)admin["Email"];
                Db.Execute("UPDATE Users SET PasswordHash=@p, MustChangePassword=1, Active=1, FailCount=0, LockedUntil=NULL WHERE Id=@i",
                    "@p", Security.Hash(password), "@i", admin["Id"]);
            }
            else
            {
                email = ((string)t["Email"]).ToLowerInvariant();
                var contact = (string)t["ContactName"];
                Db.Execute("INSERT INTO Users(Name,Email,PasswordHash,Role,MustChangePassword) VALUES(@n,@e,@p,'admin',1)",
                    "@n", contact.Length > 0 ? contact : "Admin", "@e", email, "@p", Security.Hash(password));
            }
        }
        Tenancy.Log(SuperName, "admin password reset", id, email);
        ShowCredentials((string)t["CompanyName"], (string)t["Code"], email, password);
        pnlEdit.Visible = false;
    }

    protected void ChangePassword(object sender, EventArgs e)
    {
        var hash = (string)Db.Scalar("SELECT PasswordHash FROM SuperAdmins WHERE Id=@i", "@i", SuperId);
        if (txtNew.Text.Length < 8 || !Security.Verify(txtOld.Text, hash))
        {
            lblMessage.Text = "The current password is wrong or the new one is shorter than 8 characters.";
            return;
        }
        Db.Execute("UPDATE SuperAdmins SET PasswordHash=@p WHERE Id=@i", "@p", Security.Hash(txtNew.Text), "@i", SuperId);
        Tenancy.Log(SuperName, "super password", null, "Changed own password");
        lblMessage.Text = "Password changed.";
    }
}
