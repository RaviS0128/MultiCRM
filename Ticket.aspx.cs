using System;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;

public partial class TicketPage : BasePage
{
    DataRow ticket;

    protected void Page_Load(object sender, EventArgs e)
    {
        ticket = Db.Row(@"SELECT t.*, l.Name AS Customer, l.Phone FROM Tickets t JOIN Leads l ON l.Id=t.LeadId
            WHERE t.Id=@i AND (@a=1 OR t.AssignedTo=@u OR l.OwnerId=@u)", "@i", QueryId, "@a", SeeAll, "@u", UserId);
        if (ticket == null) throw new HttpException(404, "Ticket not found");
        ddlAssigned.Enabled = IsAdmin;
        if (IsPostBack) return;

        litTitle.Text = "T-" + ticket["Id"] + " " + ticket["Subject"];
        litDetail.Text = "Customer: " + ticket["Customer"] + " " + ticket["Phone"] + "\nPriority: " + ticket["Priority"]
            + "\nCreated: " + Local(ticket["CreatedAt"]) + "\n\n" + ticket["Description"];
        ddlStatus.SelectedValue = (string)ticket["Status"];
        ddlAssigned.Items.Add(new ListItem("Unassigned", ""));
        foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users WHERE Active=1 OR Id=@o", "@o", ticket["AssignedTo"]).Rows)
            ddlAssigned.Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
        ddlAssigned.SelectedValue = Convert.ToString(ticket["AssignedTo"]);
        rpt.DataSource = Db.Query(@"SELECT n.*, u.Name AS Author FROM TicketNotes n LEFT JOIN Users u ON u.Id=n.UserId
            WHERE n.TicketId=@i ORDER BY n.Id DESC", "@i", ticket["Id"]);
        rpt.DataBind();
    }

    void Reload() { Response.Redirect("Ticket.aspx?id=" + ticket["Id"]); }

    protected void Save(object sender, EventArgs e)
    {
        object assigned = ticket["AssignedTo"];
        if (IsAdmin) assigned = ddlAssigned.SelectedValue.Length == 0 ? (object)DBNull.Value : int.Parse(ddlAssigned.SelectedValue);
        Db.Execute("UPDATE Tickets SET Status=@s, AssignedTo=@o, UpdatedAt=SYSUTCDATETIME() WHERE Id=@i",
            "@s", ddlStatus.SelectedValue, "@o", assigned, "@i", ticket["Id"]);
        Reload();
    }

    protected void AddNote(object sender, EventArgs e)
    {
        if (txtNote.Text.Trim().Length == 0) return;
        Db.Execute("INSERT INTO TicketNotes(TicketId,UserId,Body) VALUES(@t,@u,@b)", "@t", ticket["Id"], "@u", UserId, "@b", txtNote.Text.Trim());
        Reload();
    }
}
