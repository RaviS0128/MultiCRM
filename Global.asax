<%@ Application Language="C#" %>
<script runat="server">
    static System.Threading.Timer reminderTimer;

    void Application_Start(object sender, EventArgs e)
    {
        System.Web.UI.ValidationSettings.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        // Checks for due follow-ups every 2 minutes even when nobody is browsing.
        // (If IIS stops an idle site, reminders resume when it wakes up. Set the app pool to AlwaysRunning for exact timing.)
        reminderTimer = new System.Threading.Timer(delegate { Notifier.CheckDue(); Portals.PullAll(); }, null, 60000, 120000);
    }

    // The signed-in user's company travels inside the encrypted login cookie
    void Application_PostAuthenticateRequest(object sender, EventArgs e)
    {
        var identity = Context.User == null ? null : Context.User.Identity as System.Web.Security.FormsIdentity;
        if (identity == null || !identity.IsAuthenticated || identity.Ticket == null) return;
        int tenantId;
        if (int.TryParse(identity.Ticket.UserData, out tenantId)) Context.Items["TenantId"] = tenantId;
    }

    void Application_End(object sender, EventArgs e)
    {
        if (reminderTimer != null) reminderTimer.Dispose();
    }
</script>
