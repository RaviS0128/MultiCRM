using System;
using System.Collections.Generic;
using System.Web.UI.WebControls;

public partial class AiAgentPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequireAdmin();
        if (IsPostBack) return;
        var chosen = "," + CrmSettings.Get("AiSources", "whatsapp,facebook,instagram") + ",";
        foreach (var s in AiAgent.Sources)
            cblSources.Items.Add(new ListItem(AutoReply.SourceLabel(s), s) { Selected = chosen.Contains("," + s + ",") });
        chkOn.Checked = CrmSettings.Get("AiOn", "0") == "1";
        txtModel.Text = CrmSettings.Get("AiModel", "");
        txtKnowledge.Text = CrmSettings.Get("AiKnowledge", "");
        txtHandover.Text = CrmSettings.Get("AiHandoverText", "Thank you. Our team will reply to you shortly.");
        ShowKey();
    }

    void ShowKey()
    {
        litKey.Text = CrmSettings.Get("AiKey", "").Length > 0 ? "A key is saved for this company."
            : AiAgent.ApiKey.Length > 0 ? "No key of your own: the platform's key is used." : "No key yet. Without a key the AI cannot answer.";
    }

    protected void Save(object sender, EventArgs e)
    {
        var picked = new List<string>();
        foreach (ListItem i in cblSources.Items) if (i.Selected) picked.Add(i.Value);
        if (txtKey.Text.Trim().Length > 0) CrmSettings.Set("AiKey", txtKey.Text.Trim());
        CrmSettings.Set("AiOn", chkOn.Checked ? "1" : "0");
        CrmSettings.Set("AiSources", string.Join(",", picked));
        CrmSettings.Set("AiModel", txtModel.Text.Trim());
        CrmSettings.Set("AiKnowledge", txtKnowledge.Text.Trim());
        CrmSettings.Set("AiHandoverText", txtHandover.Text.Trim());
        Audit.Log(this, "settings", "ai", null, "AI agent settings saved (" + (chkOn.Checked ? "on" : "off") + ")");
        lblMessage.Text = chkOn.Checked && AiAgent.ApiKey.Length == 0 ? "Saved, but there is no API key yet, so the AI cannot answer." : "Saved.";
        ShowKey();
    }

    protected void Test(object sender, EventArgs e)
    {
        if (txtTest.Text.Trim().Length == 0) return;
        try { litReply.Text = "<b>AI:</b> " + Server.HtmlEncode(AiAgent.Test(txtTest.Text.Trim())); }
        catch (Exception ex) { litReply.Text = "<span class=\"error\">" + Server.HtmlEncode(ex.Message) + "</span>"; }
    }
}
