using System;
using System.Web.Security;
using System.Web.UI;

public partial class SiteMaster : MasterPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        var page = (BasePage)Page;
        Notifier.CheckDue(); // follow-up reminders (throttled to once a minute)
        lnkTeam.Visible = page.IsAdmin;
        lnkAudit.Visible = page.IsAdmin;
        lnkReports.Visible = page.Can("reports");
        lnkConversion.Visible = page.Can("reports");
        lnkTargets.Visible = page.Can("reports");
        lnkCustomers.Visible = page.Can("customers");
        lnkQuotes.Visible = page.Can("billing");
        lnkInvoices.Visible = page.Can("billing");
        lnkPayments.Visible = page.Can("billing");
        lnkServices.Visible = page.Can("billing");
        var bell = Notifier.Unread(page.UserId);
        litBell.Text = bell > 0 ? "<span class=\"bell-n\">" + (bell > 99 ? "99+" : bell.ToString()) + "</span>" : "";
        lnkImport.Visible = page.Can("import");
        lnkSms.Visible = page.IsAdmin;
        lnkAuto.Visible = page.IsAdmin;
        lnkAi.Visible = page.IsAdmin;
        lnkPerformance.Visible = page.Can("reports");
        lnkBuilder.Visible = page.Can("reports") || page.Can("billing") || page.Can("inventory");
        lnkInventory.Visible = page.Can("inventory");
        lnkAttendance.Visible = page.Can("payroll");
        var unread = (int)Db.Scalar("SELECT COUNT(*) FROM Leads WHERE Unread>0 AND (@a=1 OR OwnerId=@u)", "@a", page.SeeAll, "@u", page.UserId);
        lnkUnread.Visible = unread > 0;
        lnkUnread.Text = unread + " new";
        lnkCampaigns.Visible = page.Can("campaigns");
        litUser.Text = page.UserName;
    }

    protected void Logout(object sender, EventArgs e)
    {
        FormsAuthentication.SignOut();
        Response.Redirect("~/Login.aspx");
    }
}
