using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class TicketsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;
        foreach (DataRow l in Db.Query("SELECT TOP 2000 Id,Name,Phone FROM Leads WHERE (@a=1 OR OwnerId=@u) ORDER BY UpdatedAt DESC",
            "@a", SeeAll, "@u", UserId).Rows)
            ddlLead.Items.Add(new ListItem(l["Name"] + " " + l["Phone"], l["Id"].ToString()));
        var wanted = ddlLead.Items.FindByValue(Request.QueryString["lead"] ?? "");
        if (wanted != null) ddlLead.SelectedValue = wanted.Value;
        Bind();
    }

    void Bind()
    {
        gv.DataSource = Db.Query(@"SELECT t.*, l.Name AS Customer, u.Name AS Assigned FROM Tickets t
            JOIN Leads l ON l.Id=t.LeadId LEFT JOIN Users u ON u.Id=t.AssignedTo
            WHERE (@a=1 OR t.AssignedTo=@u OR l.OwnerId=@u)
            AND (@s='' OR t.Status=@s OR (@s='active' AND t.Status IN ('Open','In Progress'))) ORDER BY t.Id DESC",
            "@a", SeeAll, "@u", UserId, "@s", ddlStatus.SelectedValue);
        gv.DataBind();
    }

    protected void Filter(object sender, EventArgs e) { Bind(); }

    protected void Create(object sender, EventArgs e)
    {
        int leadId;
        var description = txtDescription.Text.Trim();
        if (!int.TryParse(ddlLead.SelectedValue, out leadId) || txtSubject.Text.Trim().Length == 0 || description.Length > 2000)
        {
            lblError.Text = "Customer and title are required (details up to 2000 characters).";
            return;
        }
        var lead = LoadLead(leadId); // permission check
        var id = Db.Scalar(@"INSERT INTO Tickets(LeadId,Subject,Description,Priority,AssignedTo) VALUES(@l,@s,@d,@p,@o);
            SELECT CAST(SCOPE_IDENTITY() AS INT);",
            "@l", leadId, "@s", txtSubject.Text.Trim(), "@d", description, "@p", ddlPriority.SelectedValue, "@o", lead["OwnerId"]);
        Response.Redirect("Ticket.aspx?id=" + id);
    }
}
