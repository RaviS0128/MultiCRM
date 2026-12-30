using System;
using System.Globalization;
using System.Web.UI.WebControls;

public partial class ServicesPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("billing");
        pnlEdit.Visible = IsAdmin;
        gv.Columns[4].Visible = IsAdmin;
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        gv.DataSource = Db.Query("SELECT * FROM Services ORDER BY Name");
        gv.DataBind();
    }

    protected void Edit(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "pick") return;
        RequireAdmin();
        var id = (int)gv.DataKeys[Convert.ToInt32(e.CommandArgument)].Value;
        var s = Db.Row("SELECT * FROM Services WHERE Id=@i", "@i", id);
        if (s == null) return;
        hfId.Value = id.ToString();
        txtName.Text = (string)s["Name"];
        txtSac.Text = (string)s["Sac"];
        txtRate.Text = ((decimal)s["Rate"]).ToString("0.##", CultureInfo.InvariantCulture);
        chkActive.Checked = (bool)s["Active"];
    }

    protected void Save(object sender, EventArgs e)
    {
        RequireAdmin();
        decimal rate;
        if (txtName.Text.Trim().Length == 0 || !TryNumber(txtRate.Text, out rate)) { lblError.Text = "Enter a name and a valid rate."; return; }
        int id;
        var sql = int.TryParse(hfId.Value, out id)
            ? "UPDATE Services SET Name=@n,Sac=@s,Rate=@r,Active=@a WHERE Id=@i"
            : "INSERT INTO Services(Name,Sac,Rate,Active) VALUES(@n,@s,@r,@a)";
        Db.Execute(sql, "@n", txtName.Text.Trim(), "@s", txtSac.Text.Trim(), "@r", rate, "@a", chkActive.Checked, "@i", id);
        Response.Redirect("Services.aspx");
    }
}
