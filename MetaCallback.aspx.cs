using System;
using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Web.UI.WebControls;

// Facebook sends the browser back here after the admin approves the connection
public partial class MetaCallbackPage : BasePage
{
    const string Purpose = "crm-meta-pages";

    protected void Page_Load(object sender, EventArgs e)
    {
        RequireAdmin();
        if (IsPostBack) return;
        try
        {
            if (!string.IsNullOrEmpty(Request.QueryString["error"]))
            {
                lblMessage.Text = "Facebook did not allow the connection. Nothing was changed.";
                return;
            }
            var cookie = Request.Cookies["crm_meta_state"];
            var state = Request.QueryString["state"];
            Response.Cookies.Add(new HttpCookie("crm_meta_state", "") { Expires = DateTime.Now.AddDays(-1), Path = "/" });
            if (cookie == null || !Security.SameText(cookie.Value, state))
            {
                lblMessage.Text = "This connection request is not valid or has expired. Please start again from Settings.";
                return;
            }
            var code = Request.QueryString["code"];
            if (string.IsNullOrEmpty(code) || !MetaConnect.Configured)
            {
                lblMessage.Text = "No login code was received. Please start again from Settings.";
                return;
            }
            var pages = MetaConnect.ListPages(MetaConnect.ExchangeCode(code));
            if (pages.Count == 0)
            {
                lblMessage.Text = "No Pages were found. You must be an admin of the Page, and the Page must be ticked on the Facebook screen. Please try again.";
                return;
            }
            // The Page tokens stay inside this encrypted, time-limited value; nothing is stored until a Page is chosen
            var payload = new Dictionary<string, object> {
                { "t", Tenancy.Current.Value }, { "u", UserId }, { "ts", DateTime.UtcNow.Ticks }, { "pages", pages } };
            var bytes = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(payload));
            hfBlob.Value = Convert.ToBase64String(MachineKey.Protect(bytes, Purpose));
            foreach (var p in pages)
                ddlPages.Items.Add(new ListItem(p.Name + (string.IsNullOrEmpty(p.InstagramName) ? "" : " (+ Instagram @" + p.InstagramName + ")"), p.Id));
            pnlPick.Visible = true;
        }
        catch (Exception ex)
        {
            lblMessage.Text = "Could not connect: " + ex.Message;
        }
    }

    protected void ConnectPage(object sender, EventArgs e)
    {
        RequireAdmin();
        try
        {
            var raw = MachineKey.Unprotect(Convert.FromBase64String(hfBlob.Value), Purpose);
            if (raw == null) throw new InvalidOperationException("expired");
            var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(raw));
            var ticks = Convert.ToInt64(data["ts"]);
            if (Convert.ToInt32(data["t"]) != Tenancy.Current.Value || Convert.ToInt32(data["u"]) != UserId
                || DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) > TimeSpan.FromMinutes(15))
                throw new InvalidOperationException("expired");

            Dictionary<string, object> chosen = null;
            foreach (var p in Json.List(data, "pages"))
                if (Json.Text(p, "Id") == ddlPages.SelectedValue) chosen = p;
            if (chosen == null) throw new InvalidOperationException("Page not found");
            var pageId = Json.Text(chosen, "Id");
            var token = Json.Text(chosen, "Token");
            var igId = Json.Text(chosen, "InstagramId");

            var error = Integrations.SetChannel("facebook", "This Facebook Page", pageId);
            if (error.Length == 0 && igId.Length > 0) error = Integrations.SetChannel("instagram", "This Instagram account", igId);
            if (error.Length > 0)
            {
                pnlPick.Visible = false;
                lblMessage.Text = error + "Nothing was changed.";
                return;
            }
            CrmSettings.Set("PageAccessToken", token);
            CrmSettings.Set("FbPageName", Json.Text(chosen, "Name"));
            if (igId.Length > 0)
            {
                CrmSettings.Set("InstagramToken", token);
                CrmSettings.Set("InstagramMode", "facebook");
            }
            MetaConnect.Subscribe(pageId, token);
            Audit.Log(this, "settings", "integrations", null, "Facebook Page connected: " + Json.Text(chosen, "Name"));
            Response.Redirect("~/Settings.aspx?fb=ok");
        }
        catch (System.Threading.ThreadAbortException) { throw; }
        catch (Exception ex)
        {
            pnlPick.Visible = false;
            lblMessage.Text = "Could not finish the connection: " + ex.Message + " Please start again from Settings.";
        }
    }
}
