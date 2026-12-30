using System;
using System.Linq;
using System.Web.UI.WebControls;

public partial class UsersPage : BasePage
{
    static readonly string[][] Labels = {
        new[] { "leads.all", "See all leads" },
        new[] { "customers", "Customers" },
        new[] { "billing", "Quotations, invoices, payments, services" },
        new[] { "reports", "Reports, conversion, targets" },
        new[] { "campaigns", "WhatsApp campaigns" },
        new[] { "import", "Import and export leads" },
        new[] { "inventory", "Inventory and stock" },
        new[] { "payroll", "Payroll and attendance" } };

    protected void Page_Load(object sender, EventArgs e)
    {
        RequireAdmin();
        if (IsPostBack) return;
        foreach (var l in Labels)
        {
            cblNew.Items.Add(new ListItem(l[1], l[0]));
            cblEdit.Items.Add(new ListItem(l[1], l[0]));
        }
        Bind();
    }

    void Bind()
    {
        gv.DataSource = Db.Query("SELECT Id,Name,Email,Role,Permissions,Active FROM Users ORDER BY Id");
        gv.DataBind();
    }

    static string Join(CheckBoxList list)
    {
        return string.Join(",", list.Items.Cast<ListItem>().Where(i => i.Selected).Select(i => i.Value).ToArray());
    }

    protected void Add(object sender, EventArgs e)
    {
        var name = txtName.Text.Trim();
        var email = txtEmail.Text.Trim().ToLowerInvariant();
        if (name.Length == 0 || email.IndexOf('@') < 1 || txtPassword.Text.Length < 8) { lblError.Text = "Enter a name, email and a password of 8+ characters."; return; }
        if ((int)Db.Scalar("SELECT COUNT(*) FROM Users WHERE Email=@e", "@e", email) > 0) { lblError.Text = "This email already exists."; return; }
        var perms = ddlRole.SelectedValue == "admin" ? "" : Join(cblNew);
        Db.Execute("INSERT INTO Users(Name,Email,PasswordHash,Role,Permissions) VALUES(@n,@e,@p,@r,@m)",
            "@n", name, "@e", email, "@p", Security.Hash(txtPassword.Text), "@r", ddlRole.SelectedValue, "@m", perms);
        Audit.Log(this, "user added", "user", null, name + " (" + email + ") as " + ddlRole.SelectedValue + (perms.Length > 0 ? ", " + perms : ""));
        Response.Redirect("Users.aspx");
    }

    protected void RowCmd(object sender, GridViewCommandEventArgs e)
    {
        var id = (int)gv.DataKeys[Convert.ToInt32(e.CommandArgument)].Value;
        if (e.CommandName == "toggle")
        {
            if (id == UserId) { lblError.Text = "You cannot disable yourself."; return; }
            Db.Execute("UPDATE Users SET Active = 1 - Active WHERE Id=@i", "@i", id);
            Audit.Log(this, "user toggled", "user", id, "Enabled/disabled member #" + id);
            Bind();
        }
        else if (e.CommandName == "edit")
        {
            var u = Db.Row("SELECT Id,Name,Role,Permissions FROM Users WHERE Id=@i", "@i", id);
            if (u == null) return;
            hfId.Value = id.ToString();
            litEditName.Text = (string)u["Name"];
            ddlEditRole.SelectedValue = (string)u["Role"];
            var have = "," + ((string)u["Permissions"]).Replace(" ", "") + ",";
            foreach (ListItem i in cblEdit.Items) i.Selected = have.IndexOf("," + i.Value + ",", StringComparison.OrdinalIgnoreCase) >= 0;
            lblEdit.Text = "";
            pnlEdit.Visible = true;
        }
    }

    int EditId()
    {
        int id;
        if (!int.TryParse(hfId.Value, out id)) throw new System.Web.HttpException(400, "No member selected");
        return id;
    }

    protected void SaveEdit(object sender, EventArgs e)
    {
        var id = EditId();
        var role = ddlEditRole.SelectedValue;
        if (role != "admin" && id == UserId) { lblEdit.Text = "You cannot remove your own admin role."; return; }
        var perms = role == "admin" ? "" : Join(cblEdit);
        Db.Execute("UPDATE Users SET Role=@r, Permissions=@m WHERE Id=@i", "@r", role, "@m", perms, "@i", id);
        Audit.Log(this, "permissions", "user", id, "Role " + role + (perms.Length > 0 ? ", permissions: " + perms : ""));
        Response.Redirect("Users.aspx");
    }

    protected void CancelEdit(object sender, EventArgs e) { pnlEdit.Visible = false; }

    protected void ResetPassword(object sender, EventArgs e)
    {
        var id = EditId();
        if (txtNewPassword.Text.Length < 8) { lblEdit.Text = "The new password needs 8+ characters."; return; }
        Db.Execute("UPDATE Users SET PasswordHash=@p, FailCount=0, LockedUntil=NULL WHERE Id=@i", "@p", Security.Hash(txtNewPassword.Text), "@i", id);
        Db.Execute("UPDATE PasswordResets SET Used=1 WHERE UserId=@i", "@i", id);
        Audit.Log(this, "password reset", "user", id, "Admin set a new password for member #" + id);
        txtNewPassword.Text = "";
        lblEdit.Text = "Password updated.";
    }
}
