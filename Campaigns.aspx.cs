using System;
using System.Collections.Generic;
using System.Data;

public partial class CampaignsPage : BasePage
{
    int id;

    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("campaigns");
        var one = int.TryParse(Request.QueryString["id"], out id);
        pnlOne.Visible = one;
        pnlList.Visible = !one;
        tmr.Enabled = one && Pending() > 0;
        if (IsPostBack) return;
        if (one) Bind();
        else
        {
            gv.DataSource = Db.Query(@"SELECT c.Id, c.TemplateName, c.CreatedAt, COUNT(r.Id) AS Total,
                SUM(CASE WHEN r.Status='Failed' THEN 1 ELSE 0 END) AS Failed,
                SUM(CASE WHEN r.Status='Pending' THEN 1 ELSE 0 END) AS Pending
                FROM Campaigns c JOIN CampaignRecipients r ON r.CampaignId=c.Id
                GROUP BY c.Id, c.TemplateName, c.CreatedAt ORDER BY c.Id DESC");
            gv.DataBind();
        }
    }

    int Pending()
    {
        return (int)Db.Scalar("SELECT COUNT(*) FROM CampaignRecipients WHERE CampaignId=@c AND Status='Pending'", "@c", id);
    }

    void Bind()
    {
        var parts = new List<string>();
        foreach (DataRow r in Db.Query("SELECT Status, COUNT(*) AS N FROM CampaignRecipients WHERE CampaignId=@c GROUP BY Status", "@c", id).Rows)
            parts.Add(r["Status"] + ": " + r["N"]);
        litSummary.Text = "C-" + id + "   " + string.Join("   |   ", parts);
        gvPeople.DataSource = Db.Query(@"SELECT l.Name, r.Phone, r.Status, r.Error FROM CampaignRecipients r
            JOIN Leads l ON l.Id=r.LeadId WHERE r.CampaignId=@c ORDER BY r.Id", "@c", id);
        gvPeople.DataBind();
        btnStop.Visible = Pending() > 0;
    }

    protected void Tick(object sender, EventArgs e)
    {
        if (!pnlOne.Visible) return;
        WhatsApp.SendBatch(id, 3);
        tmr.Enabled = Pending() > 0;
        Bind();
    }

    protected void Stop(object sender, EventArgs e)
    {
        Db.Execute("UPDATE CampaignRecipients SET Status='Cancelled', UpdatedAt=SYSUTCDATETIME() WHERE CampaignId=@c AND Status='Pending'", "@c", id);
        tmr.Enabled = false;
        Bind();
    }
}
