using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web.UI.WebControls;

public partial class AutoReplyPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequireAdmin();
        if (IsPostBack) return;
        var chosen = "," + CrmSettings.Get("AutoSources", "") + ",";
        foreach (var s in AutoReply.Sources)
            cblSources.Items.Add(new ListItem(AutoReply.SourceLabel(s), s) { Selected = chosen.Contains("," + s + ",") });
        chkEmail.Checked = CrmSettings.Get("AutoEmailOn", "0") == "1";
        txtSubject.Text = CrmSettings.Get("AutoEmailSubject", "Thank you for your enquiry");
        txtEmailBody.Text = CrmSettings.Get("AutoEmailBody", "Hello {name},\n\nThank you for contacting {company}. We have received your enquiry and our team will get back to you shortly.\n\n{company}\n{phone}");
        txtEmailOff.Text = CrmSettings.Get("AutoEmailBodyOff", "");
        chkChat.Checked = CrmSettings.Get("AutoChatOn", "0") == "1";
        txtChat.Text = CrmSettings.Get("AutoChatText", "Hello {name}, thank you for contacting {company}. We will reply shortly.");
        txtChatOff.Text = CrmSettings.Get("AutoChatTextOff", "");
        chkTpl.Checked = CrmSettings.Get("AutoTplOn", "0") == "1";
        txtTpl.Text = CrmSettings.Get("AutoTemplate", "");
        txtLang.Text = CrmSettings.Get("AutoLang", "en");
        chkTplName.Checked = CrmSettings.Get("AutoTplName", "0") == "1";
        chkHours.Checked = CrmSettings.Get("AutoHoursOn", "0") == "1";
        txtStart.Text = CrmSettings.Get("AutoStart", "09:00");
        txtEnd.Text = CrmSettings.Get("AutoEnd", "18:00");
        txtOffset.Text = CrmSettings.Get("AutoOffset", "330");
        LoadLog();
    }

    static string Flag(bool b) { return b ? "1" : "0"; }

    protected void Save(object sender, EventArgs e)
    {
        RequireAdmin();
        TimeSpan start, end;
        int offset;
        if (!TimeSpan.TryParse(txtStart.Text, CultureInfo.InvariantCulture, out start) || !TimeSpan.TryParse(txtEnd.Text, CultureInfo.InvariantCulture, out end)
            || !int.TryParse(txtOffset.Text, out offset) || offset < -720 || offset > 840)
        {
            lblMessage.Text = "Check the working hours and time zone.";
            return;
        }
        if (chkTpl.Checked && txtTpl.Text.Trim().Length == 0)
        {
            lblMessage.Text = "Enter the approved WhatsApp template name, or switch the template reply off.";
            return;
        }
        var picked = new List<string>();
        foreach (ListItem i in cblSources.Items) if (i.Selected) picked.Add(i.Value);
        CrmSettings.Set("AutoSources", string.Join(",", picked));
        CrmSettings.Set("AutoEmailOn", Flag(chkEmail.Checked));
        CrmSettings.Set("AutoEmailSubject", txtSubject.Text.Trim());
        CrmSettings.Set("AutoEmailBody", txtEmailBody.Text.Trim());
        CrmSettings.Set("AutoEmailBodyOff", txtEmailOff.Text.Trim());
        CrmSettings.Set("AutoChatOn", Flag(chkChat.Checked));
        CrmSettings.Set("AutoChatText", txtChat.Text.Trim());
        CrmSettings.Set("AutoChatTextOff", txtChatOff.Text.Trim());
        CrmSettings.Set("AutoTplOn", Flag(chkTpl.Checked));
        CrmSettings.Set("AutoTemplate", txtTpl.Text.Trim());
        CrmSettings.Set("AutoLang", txtLang.Text.Trim().Length == 0 ? "en" : txtLang.Text.Trim());
        CrmSettings.Set("AutoTplName", Flag(chkTplName.Checked));
        CrmSettings.Set("AutoHoursOn", Flag(chkHours.Checked));
        CrmSettings.Set("AutoStart", start.ToString(@"hh\:mm"));
        CrmSettings.Set("AutoEnd", end.ToString(@"hh\:mm"));
        CrmSettings.Set("AutoOffset", offset.ToString(CultureInfo.InvariantCulture));
        Audit.Log(this, "settings", "autoreply", null, "Auto reply settings saved");
        lblMessage.Text = "Saved.";
        LoadLog();
    }

    void LoadLog()
    {
        var rows = Db.Query(@"SELECT TOP 20 c.CreatedAt, c.Channel, c.Target, c.Status, c.Detail, c.LeadId, l.Name
            FROM CommLog c JOIN Leads l ON l.Id=c.LeadId WHERE LEFT(c.Body,6)='[Auto]' ORDER BY c.Id DESC");
        if (rows.Rows.Count == 0) { litLog.Text = "<p class=\"mute\">Nothing sent yet.</p>"; return; }
        var sb = new StringBuilder("<table class=\"grid\"><tr><th>Time (UTC)</th><th>Lead</th><th>Channel</th><th>To</th><th>Result</th></tr>");
        foreach (System.Data.DataRow r in rows.Rows)
            sb.Append("<tr><td>" + ((DateTime)r["CreatedAt"]).ToString("dd MMM HH:mm") + "</td><td><a href=\"Lead.aspx?id=" + r["LeadId"] + "\">"
                + Server.HtmlEncode(Convert.ToString(r["Name"])) + "</a></td><td>" + Server.HtmlEncode(Convert.ToString(r["Channel"])) + "</td><td>"
                + Server.HtmlEncode(Convert.ToString(r["Target"])) + "</td><td>" + Server.HtmlEncode(Convert.ToString(r["Status"]))
                + (Convert.ToString(r["Detail"]).Length > 0 ? " - " + Server.HtmlEncode(Convert.ToString(r["Detail"])) : "") + "</td></tr>");
        sb.Append("</table>");
        litLog.Text = sb.ToString();
    }
}
