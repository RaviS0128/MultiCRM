using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI.WebControls;

public partial class ConversionPage : BasePage
{
    // Date filter uses India time
    const string Where = @" FROM Leads WHERE (@a=1 OR OwnerId=@u) AND (@so='' OR Source=@so) AND (@o=0 OR OwnerId=@o)
        AND (@f IS NULL OR DATEADD(MINUTE,330,CreatedAt)>=@f) AND (@t IS NULL OR DATEADD(MINUTE,330,CreatedAt)<DATEADD(DAY,1,@t))";

    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("reports");
        pnlSend.Visible = Can("campaigns"); // it costs money
        ddlOwner.Visible = SeeAll;
        if (IsPostBack) return;
        ddlOwner.Items.Add(new ListItem("All members", "0"));
        foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users ORDER BY Name").Rows)
            ddlOwner.Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
        Bind();
    }

    object[] Args()
    {
        DateTime from, to;
        return new object[] {
            "@a", SeeAll, "@u", UserId, "@so", ddlSource.SelectedValue, "@o", SeeAll ? int.Parse(ddlOwner.SelectedValue) : 0,
            "@f", TryDate(txtFrom.Text, out from) ? (object)from : null,
            "@t", TryDate(txtTo.Text, out to) ? (object)to : null };
    }

    void Bind()
    {
        var s = Db.Row(@"SELECT COUNT(*) AS Total, ISNULL(SUM(CASE WHEN Stage='Won' THEN 1 ELSE 0 END),0) AS Won,
            ISNULL(SUM(CASE WHEN Stage='Lost' THEN 1 ELSE 0 END),0) AS Lost" + Where, Args());
        int total = (int)s["Total"], won = (int)s["Won"], lost = (int)s["Lost"];
        lnkAll.Text = total.ToString();
        lnkWon.Text = won.ToString();
        lnkLost.Text = lost.ToString();
        lnkPending.Text = (total - won - lost).ToString();
        litRate.Text = total == 0 ? "-" : (100m * won / total).ToString("0.#") + "%";

        var filter = new Dictionary<string, string> {
            { "lost", " AND Stage='Lost'" }, { "notwon", " AND Stage<>'Won'" },
            { "pending", " AND Stage NOT IN ('Won','Lost')" }, { "won", " AND Stage='Won'" }, { "all", "" } };
        var rows = Db.Query(@"SELECT TOP 500 Id,Name,Phone,Source,Stage,
            CASE WHEN WaOptOut=1 THEN 'Opt-out' WHEN Phone='' THEN 'No number' WHEN WaOptIn=1 THEN 'Opt-in' ELSE 'No consent' END AS WhatsApp"
            + Where + filter[ddlShow.SelectedValue] + " ORDER BY Id DESC", Args());
        gv.DataSource = rows;
        gv.DataBind();
        lblInfo.Text = rows.Rows.Count == 500 ? "Only the newest 500 leads are shown. Use the date filter." : "";
    }

    protected void Show(object sender, EventArgs e) { Bind(); }

    protected void Pick(object sender, EventArgs e)
    {
        ddlShow.SelectedValue = ((LinkButton)sender).CommandArgument;
        Bind();
    }

    List<int> Selected()
    {
        var ids = new List<int>();
        foreach (GridViewRow row in gv.Rows)
            if (((CheckBox)row.FindControl("chk")).Checked) ids.Add((int)gv.DataKeys[row.RowIndex].Value);
        return ids;
    }

    protected void SaveConsent(object sender, EventArgs e)
    {
        RequirePermission("campaigns");
        var ids = Selected();
        if (ids.Count == 0 || !chkConsent.Checked) { lblError.Text = "Select leads and tick the consent box."; return; }
        foreach (var id in ids) Db.Execute("UPDATE Leads SET WaOptIn=1 WHERE Id=@i AND WaOptOut=0", "@i", id);
        chkConsent.Checked = false;
        Bind();
    }

    protected void Send(object sender, EventArgs e)
    {
        RequirePermission("campaigns");
        var ids = Selected();
        var template = txtTemplate.Text.Trim();
        if (ids.Count == 0 || template.Length == 0 || txtLanguage.Text.Trim().Length == 0)
        {
            lblError.Text = "Select leads and enter the template name and language.";
            return;
        }
        int count;
        var campaign = WhatsApp.CreateCampaign(ids, template, txtLanguage.Text.Trim(), chkName.Checked, UserId, out count);
        if (campaign == 0) { lblError.Text = "None of the selected leads is eligible (check phone, opt-in, opt-out, Won)."; return; }
        Audit.Log(this, "campaign", "campaign", campaign, "WhatsApp campaign created for " + count + " leads (template " + template + ")");
        Response.Redirect("Campaigns.aspx?id=" + campaign);
    }
}
