using System;
using System.Data;
using System.Linq;
using System.Text;
using System.Web.UI.WebControls;

public partial class LeadsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        btnExport.Visible = Can("import");
        var seconds = CrmSettings.RefreshSeconds;
        tmr.Enabled = seconds > 0;
        if (seconds > 0) tmr.Interval = seconds * 1000;
        if (IsPostBack) return;
        ddlStage.Items.Add(new ListItem("All stages", ""));
        foreach (var s in LeadService.Stages) ddlStage.Items.Add(s);
        Bind();
    }

    DataTable Leads()
    {
        return Db.Query(@"SELECT l.*, u.Name AS Owner FROM Leads l LEFT JOIN Users u ON u.Id=l.OwnerId
            WHERE (@a=1 OR l.OwnerId=@u) AND (@st='' OR l.Stage=@st) AND (@so='' OR l.Source=@so)
            AND (@q='' OR CHARINDEX(@q, l.Name + ' ' + l.Phone + ' ' + l.Email + ' ' + l.Service + ' ' + l.Tags) > 0)
            ORDER BY l.UpdatedAt DESC",
            "@a", SeeAll, "@u", UserId, "@st", ddlStage.SelectedValue, "@so", ddlSource.SelectedValue, "@q", txtSearch.Text.Trim());
    }

    void Bind()
    {
        gvLeads.DataSource = Leads();
        gvLeads.DataBind();
        rptStages.DataSource = Db.Query("SELECT Stage, COUNT(*) AS Total FROM Leads WHERE (@a=1 OR OwnerId=@u) GROUP BY Stage",
            "@a", SeeAll, "@u", UserId);
        rptStages.DataBind();
    }

    protected void AutoRefresh(object sender, EventArgs e) { Bind(); }

    protected void Search(object sender, EventArgs e) { gvLeads.PageIndex = 0; Bind(); }

    protected void ChangePage(object sender, GridViewPageEventArgs e) { gvLeads.PageIndex = e.NewPageIndex; Bind(); }

    protected void AddLead(object sender, EventArgs e)
    {
        if (txtName.Text.Trim().Length == 0) { lblError.Text = "Name is required."; return; }
        var id = Db.Scalar(@"INSERT INTO Leads(Name,Phone,Email,Service,Source,OwnerId) VALUES(@n,@p,@e,@s,'manual',@u);
            SELECT CAST(SCOPE_IDENTITY() AS INT);",
            "@n", txtName.Text.Trim(), "@p", txtPhone.Text.Trim(), "@e", txtEmail.Text.Trim(), "@s", txtService.Text.Trim(), "@u", UserId);
        Response.Redirect("Lead.aspx?id=" + id);
    }

    static string Csv(object value)
    {
        var s = Convert.ToString(value);
        if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s; // protects against Excel formula injection
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    protected void Export(object sender, EventArgs e)
    {
        RequirePermission("import");
        Audit.Log(this, "export", "lead", null, "Leads exported to CSV");
        var cols = new[] { "Name", "Phone", "Email", "Service", "Source", "Stage", "Value", "Owner", "CreatedAt" };
        var sb = new StringBuilder(string.Join(",", cols) + "\r\n");
        foreach (DataRow r in Leads().Rows)
            sb.Append(string.Join(",", cols.Select(c => Csv(r[c]))) + "\r\n");
        Response.Clear();
        Response.ContentType = "text/csv";
        Response.AddHeader("Content-Disposition", "attachment; filename=leads.csv");
        Response.BinaryWrite(Encoding.UTF8.GetPreamble());
        Response.Write(sb.ToString());
        Response.End();
    }
}
