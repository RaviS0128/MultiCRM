using System;
using System.Configuration;
using System.Web;
using System.Data.SqlClient;
using System.Globalization;

public partial class SettingsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        pnlBusiness.Visible = IsAdmin;
        pnlIntegrations.Visible = IsAdmin;
        pnlConnect.Visible = IsAdmin;
        pnlOwn.Visible = IsAdmin;
        if (!IsPostBack && MustChangePassword) lblMessage.Text = "Please choose your own password to continue.";
        if (IsPostBack || !IsAdmin) return;
        txtBusiness.Text = CrmSettings.BusinessName;
        txtAddress.Text = CrmSettings.Get("Address", "");
        txtPhone.Text = CrmSettings.Get("Phone", "");
        txtEmail.Text = CrmSettings.Get("Email", "");
        txtGstin.Text = CrmSettings.Get("Gstin", "");
        txtPrefix.Text = CrmSettings.Get("InvoicePrefix", "INV-");
        txtTax.Text = CrmSettings.Get("DefaultTax", "18");
        txtTerms.Text = CrmSettings.Get("DefaultTerms", "");
        txtBank.Text = CrmSettings.Get("BankDetails", "");
        txtRefresh.Text = CrmSettings.RefreshSeconds.ToString(CultureInfo.InvariantCulture);
        chkNotifyEmail.Checked = CrmSettings.Get("NotifyEmail", "0") == "1";
        LoadIntegrations();
        if (Request.QueryString["fb"] == "ok") lblConnect.Text = "Facebook connected.";
    }

    void LoadSources()
    {
        var sb = new System.Text.StringBuilder();
        if (MetaConnect.SiteUrl.Length == 0)
            sb.Append("<p class=\"mute\">The platform owner must set SiteUrl in Web.config before these addresses can be shown.</p>");
        else
        {
            sb.Append("<table class=\"grid\"><tr><th>Portal</th><th>Address to paste</th></tr>");
            foreach (var p in Portals.Platforms)
                sb.Append("<tr><td>" + Portals.Label(p) + "</td><td><code style=\"word-break:break-all\">" + Server.HtmlEncode(Portals.Url(p)) + "</code></td></tr>");
            sb.Append("</table>");
        }
        litSources.Text = sb.ToString();
        if (ddlSrcReset.Items.Count == 0)
            foreach (var p in Portals.Platforms) ddlSrcReset.Items.Add(new System.Web.UI.WebControls.ListItem(Portals.Label(p), p));
        var hasKey = CrmSettings.Get("IndiaMartPullKey", "").Length > 0;
        btnImPull.Visible = hasKey;
        btnImRemove.Visible = hasKey;
        litImStatus.Text = hasKey ? Server.HtmlEncode("Key saved. " + CrmSettings.Get("IndiaMartPullStatus", "Not fetched yet.")) : "";
    }

    protected void ResetSource(object sender, EventArgs e)
    {
        RequireAdmin();
        if (!Portals.Valid(ddlSrcReset.SelectedValue)) return;
        Portals.ResetKey(ddlSrcReset.SelectedValue);
        Audit.Log(this, "settings", "integrations", null, "New lead source address for " + Portals.Label(ddlSrcReset.SelectedValue));
        LoadSources();
        lblSources.Text = "New address created for " + Portals.Label(ddlSrcReset.SelectedValue) + ". Update it in that portal.";
    }

    protected void SaveImKey(object sender, EventArgs e)
    {
        RequireAdmin();
        var key = txtImKey.Text.Trim();
        if (key.Length == 0) { lblSources.Text = "Enter the Pull API key."; return; }
        CrmSettings.Set("IndiaMartPullKey", key);
        CrmSettings.Set("IndiaMartLastTry", "");
        CrmSettings.Set("IndiaMartLastPull", "");
        CrmSettings.Set("IndiaMartPullStatus", "Not fetched yet.");
        Audit.Log(this, "settings", "integrations", null, "IndiaMART Pull key saved");
        LoadSources();
        lblSources.Text = "Key saved. Click Fetch now, or wait a few minutes.";
    }

    protected void PullNow(object sender, EventArgs e)
    {
        RequireAdmin();
        var message = Portals.Pull();
        LoadSources();
        LoadEvents();
        lblSources.Text = message;
    }

    protected void RemoveImKey(object sender, EventArgs e)
    {
        RequireAdmin();
        CrmSettings.Set("IndiaMartPullKey", "");
        Audit.Log(this, "settings", "integrations", null, "IndiaMART Pull key removed");
        LoadSources();
    }

    void LoadEvents()
    {
        var sb = new System.Text.StringBuilder();
        var rows = Db.Query("SELECT TOP 15 Channel, Summary, CreatedAt FROM WebhookEvents ORDER BY Id DESC");
        if (rows.Rows.Count == 0) sb.Append("<p class=\"mute\">Nothing received yet.</p>");
        else
        {
            sb.Append("<table class=\"grid\"><tr><th>Time (UTC)</th><th>Channel</th><th>Event</th></tr>");
            foreach (System.Data.DataRow r in rows.Rows)
                sb.Append("<tr><td>" + ((DateTime)r["CreatedAt"]).ToString("dd MMM HH:mm") + "</td><td>"
                    + Server.HtmlEncode(Convert.ToString(r["Channel"])) + "</td><td>"
                    + Server.HtmlEncode(Convert.ToString(r["Summary"])) + "</td></tr>");
            sb.Append("</table>");
        }
        litEvents.Text = sb.ToString();
    }

    void LoadConnect()
    {
        LoadSources();
        LoadEvents();
        var pageId = Integrations.Channel("facebook");
        var pageName = CrmSettings.Get("FbPageName", "");
        var hasToken = CrmSettings.Get("PageAccessToken", "").Length > 0;
        litConnected.Text = pageId.Length > 0 && hasToken
            ? "Connected: <b>" + Server.HtmlEncode(pageName.Length > 0 ? pageName : "Facebook Page") + "</b> (ID " + Server.HtmlEncode(pageId) + ")"
              + (Integrations.Channel("instagram").Length > 0 ? " and Instagram account ID " + Server.HtmlEncode(Integrations.Channel("instagram")) : "")
            : "Not connected.";
        btnConnect.Text = pageId.Length > 0 && hasToken ? "Reconnect / change Page" : "Connect with Facebook";
        btnConnect.Visible = MetaConnect.Configured;
        btnDisconnect.Visible = hasToken;
        btnCheck.Visible = hasToken;
        if (!MetaConnect.Configured)
            litConnected.Text += "<br /><span class=\"mute\">The platform owner has not set up Facebook login yet (MetaAppId, AppSecret and SiteUrl in Web.config). Use Option 2 or 3.</span>";

        var site = MetaConnect.SiteUrl;
        var verify = CrmSettings.Get("OwnVerifyToken", "");
        litOwnUrl.Text = Server.HtmlEncode(site.Length > 0 ? site + "/Webhook.ashx?c=" + Integrations.CompanyCode() : "(the platform owner must set SiteUrl)");
        litOwnVerify.Text = verify.Length > 0 ? Server.HtmlEncode(verify) : "(click Generate new verify token)";
        litOwnSecretSaved.Text = CrmSettings.Get("OwnAppSecret", "").Length > 0 ? "(secret saved)" : "";
        litOwnIgSaved.Text = CrmSettings.Get("OwnInstagramAppSecret", "").Length > 0 ? "(secret saved)" : "";
    }

    protected void ConnectFacebook(object sender, EventArgs e)
    {
        RequireAdmin();
        if (!MetaConnect.Configured) { lblConnect.Text = "Facebook login is not set up on this platform."; return; }
        var state = Security.NewToken().Substring(0, 32);
        Response.Cookies.Add(new HttpCookie("crm_meta_state", state)
        {
            HttpOnly = true, Secure = Request.IsSecureConnection, Expires = DateTime.Now.AddMinutes(10), Path = "/", SameSite = SameSiteMode.Lax
        });
        Response.Redirect(MetaConnect.LoginUrl(state), false);
        Context.ApplicationInstance.CompleteRequest();
    }

    protected void CheckConnection(object sender, EventArgs e)
    {
        RequireAdmin();
        try { lblConnect.Text = "Connection is working: " + MetaConnect.Ping(CrmSettings.Get("PageAccessToken", "")); }
        catch (Exception ex) { lblConnect.Text = "The connection is not working: " + ex.Message + " Use Reconnect."; }
        LoadConnect();
    }

    protected void Disconnect(object sender, EventArgs e)
    {
        RequireAdmin();
        var pageId = Integrations.Channel("facebook");
        var token = CrmSettings.Get("PageAccessToken", "");
        if (pageId.Length > 0 && token.Length > 0)
            try { MetaConnect.Unsubscribe(pageId, token); } catch (Exception) { }
        Integrations.SetChannel("facebook", "Facebook Page", "");
        Integrations.SetChannel("instagram", "Instagram account", "");
        CrmSettings.Set("PageAccessToken", "");
        CrmSettings.Set("InstagramToken", "");
        CrmSettings.Set("InstagramMode", "");
        CrmSettings.Set("FbPageName", "");
        Audit.Log(this, "settings", "integrations", null, "Facebook and Instagram disconnected");
        lblConnect.Text = "Disconnected.";
        LoadIntegrations();
        LoadConnect();
    }

    protected void SaveOwn(object sender, EventArgs e)
    {
        RequireAdmin();
        if (txtOwnSecret.Text.Trim().Length > 0) CrmSettings.Set("OwnAppSecret", txtOwnSecret.Text.Trim());
        if (txtOwnIgSecret.Text.Trim().Length > 0) CrmSettings.Set("OwnInstagramAppSecret", txtOwnIgSecret.Text.Trim());
        if (CrmSettings.Get("OwnVerifyToken", "").Length == 0) CrmSettings.Set("OwnVerifyToken", Security.NewToken().Substring(0, 24));
        Audit.Log(this, "settings", "integrations", null, "Own Meta app settings saved");
        lblOwn.Text = "Saved.";
        LoadConnect();
    }

    protected void NewVerify(object sender, EventArgs e)
    {
        RequireAdmin();
        CrmSettings.Set("OwnVerifyToken", Security.NewToken().Substring(0, 24));
        lblOwn.Text = "New verify token created. Enter it in your Meta app's webhook settings.";
        LoadConnect();
    }

    void LoadIntegrations()
    {
        LoadConnect();
        txtFbId.Text = Channel("facebook");
        txtIgId.Text = Channel("instagram");
        txtWaId.Text = Channel("whatsapp");
        litFbSaved.Text = CrmSettings.Get("PageAccessToken", "").Length > 0 ? "(token saved)" : "";
        litIgSaved.Text = CrmSettings.Get("InstagramToken", "").Length > 0 ? "(token saved)" : "";
        litWaSaved.Text = CrmSettings.Get("WhatsAppToken", "").Length > 0 ? "(token saved)" : "";
        var site = (ConfigurationManager.AppSettings["SiteUrl"] ?? "").Trim().TrimEnd('/');
        litCallback.Text = site.Length > 0 ? "Webhook callback URL: " + Server.HtmlEncode(site + "/Webhook.ashx") : "";
    }

    string Channel(string name) { return Integrations.Channel(name); }

    // Connects (or disconnects) one channel by hand. Returns an error text, or "" when saved.
    string SaveChannel(string name, string label, string externalId, string tokenKey, string token)
    {
        var error = Integrations.SetChannel(name, label, externalId);
        if (error.Length > 0) return error;
        if (token.Trim().Length > 0) CrmSettings.Set(tokenKey, token.Trim());
        return "";
    }

    protected void SaveIntegrations(object sender, EventArgs e)
    {
        RequireAdmin();
        var error = SaveChannel("facebook", "Facebook Page", txtFbId.Text, "PageAccessToken", txtFbToken.Text)
            + SaveChannel("instagram", "Instagram account", txtIgId.Text, "InstagramToken", txtIgToken.Text)
            + SaveChannel("whatsapp", "WhatsApp number", txtWaId.Text, "WhatsAppToken", txtWaToken.Text);
        // the phone number ID is also used when sending
        if (txtWaId.Text.Trim().Length > 0) CrmSettings.Set("WhatsAppPhoneNumberId", txtWaId.Text.Trim());
        Audit.Log(this, "settings", "integrations", null, "Integrations saved" + (error.Length > 0 ? " (with errors)" : ""));
        LoadIntegrations();
        lblIntegrations.Text = error.Length > 0 ? error : "Saved.";
    }

    protected void Save(object sender, EventArgs e)
    {
        RequireAdmin();
        decimal tax;
        int refresh;
        if (txtBusiness.Text.Trim().Length == 0 || !TryNumber(txtTax.Text, out tax) || tax > 100
            || !int.TryParse(txtRefresh.Text, out refresh) || refresh < 0)
        {
            lblMessage.Text = "Enter a valid business name, Tax % and refresh seconds.";
            return;
        }
        CrmSettings.Set("BusinessName", txtBusiness.Text.Trim());
        CrmSettings.Set("Address", txtAddress.Text.Trim());
        CrmSettings.Set("Phone", txtPhone.Text.Trim());
        CrmSettings.Set("Email", txtEmail.Text.Trim());
        CrmSettings.Set("Gstin", txtGstin.Text.Trim().ToUpperInvariant());
        CrmSettings.Set("InvoicePrefix", txtPrefix.Text.Trim());
        CrmSettings.Set("DefaultTax", tax.ToString("0.##", CultureInfo.InvariantCulture));
        CrmSettings.Set("DefaultTerms", txtTerms.Text.Trim());
        CrmSettings.Set("BankDetails", txtBank.Text.Trim());
        CrmSettings.Set("RefreshSeconds", refresh.ToString(CultureInfo.InvariantCulture));
        CrmSettings.Set("NotifyEmail", chkNotifyEmail.Checked ? "1" : "0");
        Audit.Log(this, "settings", "settings", null, "Business settings saved");
        Response.Redirect("Settings.aspx");
    }

    protected void ChangePassword(object sender, EventArgs e)
    {
        var hash = (string)Db.Scalar("SELECT PasswordHash FROM Users WHERE Id=@i", "@i", UserId);
        if (txtNew.Text.Length < 8 || !Security.Verify(txtOld.Text, hash))
        {
            lblMessage.Text = "The current password is wrong or the new one is shorter than 8 characters.";
            return;
        }
        Db.Execute("UPDATE Users SET PasswordHash=@p, MustChangePassword=0 WHERE Id=@i", "@p", Security.Hash(txtNew.Text), "@i", UserId);
        Audit.Log(this, "password", "user", UserId, "Changed own password");
        if (MustChangePassword) Response.Redirect("~/Dashboard.aspx");
        lblMessage.Text = "Password changed.";
    }
}
