using System;
using System.Data;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Comms : UserControl
{
    DataRow lead;

    BasePage Me { get { return (BasePage)Page; } }

    protected void Page_Load(object sender, EventArgs e)
    {
        lead = Db.Row("SELECT * FROM Leads WHERE Id=@i AND (@a=1 OR OwnerId=@u)",
            "@i", Request.QueryString["id"], "@a", Me.SeeAll, "@u", Me.UserId);
        if (lead == null) throw new HttpException(404, "Lead not found");
        if (IsPostBack) return;
        litEmail.Text = (string)lead["Email"] == "" ? "Add an email to the lead first" : (string)lead["Email"];
        ddlSms.Items.Add(new ListItem("-- select template --", ""));
        foreach (DataRow t in Db.Query("SELECT Id,Title FROM SmsTemplates ORDER BY Title").Rows)
            ddlSms.Items.Add(new ListItem((string)t["Title"], t["Id"].ToString()));
        rpt.DataSource = Db.Query("SELECT TOP 20 * FROM CommLog WHERE LeadId=@i ORDER BY Id DESC", "@i", lead["Id"]);
        rpt.DataBind();
    }

    void Reload() { Response.Redirect("Lead.aspx?id=" + lead["Id"]); }

    protected void SendEmail(object sender, EventArgs e)
    {
        var to = ((string)lead["Email"]).Trim();
        var subject = txtSubject.Text.Trim();
        var body = txtBody.Text.Trim();
        if (to.Length == 0 || subject.Length == 0 || body.Length == 0 || body.Length > 4000)
        {
            lblError.Text = "Lead email, subject and message (up to 4000 characters) are required.";
            return;
        }
        var status = Meta.DemoMode ? "Demo" : "Sent";
        var detail = "";
        try { Messaging.Email(to, subject, body); }
        catch (Exception ex) { status = "Failed"; detail = ex.Message; }
        Messaging.Log(lead["Id"], "Email", to, subject + "\n" + body, status, detail, Me.UserId);
        Reload();
    }

    protected void SendSms(object sender, EventArgs e)
    {
        var phone = WhatsApp.Normalize((string)lead["Phone"]);
        int id;
        var t = int.TryParse(ddlSms.SelectedValue, out id) ? Db.Row("SELECT * FROM SmsTemplates WHERE Id=@i", "@i", id) : null;
        if (phone == null || t == null) { lblError.Text = "A valid lead phone number and an SMS template are required."; return; }
        var message = ((string)t["Body"]).Replace("{name}", (string)lead["Name"]);
        var status = Meta.DemoMode ? "Demo" : "Sent to API";
        string detail;
        try { detail = Messaging.Sms(phone, message, (string)t["DltTemplateId"]); }
        catch (Exception ex) { status = "Failed"; detail = ex.Message; }
        Messaging.Log(lead["Id"], "SMS", phone, message, status, detail, Me.UserId);
        Reload();
    }
}
