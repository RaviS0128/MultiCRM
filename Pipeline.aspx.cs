using System;
using System.Web.UI.WebControls;

public partial class PipelinePage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        rptStages.DataSource = LeadService.Stages;
        rptStages.DataBind();
    }

    protected void BindColumn(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;
        var leads = (Repeater)e.Item.FindControl("rptLeads");
        leads.DataSource = Db.Query(@"SELECT TOP 50 l.Id,l.Name,l.Source,l.Priority,u.Name AS Owner FROM Leads l
            LEFT JOIN Users u ON u.Id=l.OwnerId WHERE l.Stage=@s AND (@a=1 OR l.OwnerId=@u) ORDER BY l.UpdatedAt DESC",
            "@s", (string)e.Item.DataItem, "@a", SeeAll, "@u", UserId);
        leads.DataBind();
    }

    protected void Move(object sender, CommandEventArgs e)
    {
        var lead = LoadLead(Convert.ToInt32(e.CommandArgument)); // permission check
        var at = Array.IndexOf(LeadService.Stages, (string)lead["Stage"]) + (e.CommandName == "next" ? 1 : -1);
        if (at >= 0 && at < LeadService.Stages.Length)
            Db.Execute("UPDATE Leads SET Stage=@s, UpdatedAt=SYSUTCDATETIME() WHERE Id=@i", "@s", LeadService.Stages[at], "@i", lead["Id"]);
        if (at >= 0 && at < LeadService.Stages.Length)
            Audit.Log(this, "stage", "lead", (int)lead["Id"], lead["Name"] + ": " + lead["Stage"] + " -> " + LeadService.Stages[at]);
        Response.Redirect("Pipeline.aspx");
    }
}
