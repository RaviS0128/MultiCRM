using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

// "Connect with Facebook": OAuth login, Page list, and webhook subscription for the platform's Meta app
public static class MetaConnect
{
    public class PageInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Token { get; set; }
        public string InstagramId { get; set; }
        public string InstagramName { get; set; }
    }

    public const string Scopes = "pages_show_list,pages_read_engagement,pages_manage_metadata,pages_messaging,leads_retrieval,instagram_basic,instagram_manage_messages";

    static string Setting(string key) { return (ConfigurationManager.AppSettings[key] ?? "").Trim(); }

    public static string AppId { get { return Setting("MetaAppId"); } }
    public static bool Configured { get { return AppId.Length > 0 && Setting("AppSecret").Length > 0 && SiteUrl.Length > 0; } }

    public static string SiteUrl { get { return Setting("SiteUrl").TrimEnd('/'); } }
    public static string RedirectUri { get { return SiteUrl + "/MetaCallback.aspx"; } }

    static string Graph(string path) { return "https://graph.facebook.com/" + Setting("GraphVersion") + "/" + path; }

    public static string LoginUrl(string state)
    {
        return "https://www.facebook.com/" + Setting("GraphVersion") + "/dialog/oauth?client_id=" + Uri.EscapeDataString(AppId)
            + "&redirect_uri=" + Uri.EscapeDataString(RedirectUri) + "&state=" + Uri.EscapeDataString(state)
            + "&scope=" + Uri.EscapeDataString(Scopes) + "&response_type=code";
    }

    // GET (no body) or POST (form) to the Graph API; the token goes in the Authorization header, never in a logged URL
    static Dictionary<string, object> Request(string method, string url, string token, string formBody)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = method;
        req.Timeout = 15000;
        if (!string.IsNullOrEmpty(token)) req.Headers["Authorization"] = "Bearer " + token;
        try
        {
            if (formBody != null)
            {
                req.ContentType = "application/x-www-form-urlencoded";
                var bytes = Encoding.UTF8.GetBytes(formBody);
                using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            }
            using (var res = req.GetResponse())
            using (var r = new StreamReader(res.GetResponseStream()))
                return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(r.ReadToEnd());
        }
        catch (WebException ex)
        {
            var detail = ex.Message;
            if (ex.Response != null)
                using (var r = new StreamReader(ex.Response.GetResponseStream()))
                {
                    var text = r.ReadToEnd();
                    try
                    {
                        var error = Json.Obj(new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text), "error");
                        if (error != null) detail = Json.Text(error, "message");
                    }
                    catch (Exception) { detail = text.Length > 300 ? text.Substring(0, 300) : text; }
                }
            throw new InvalidOperationException("Facebook said: " + detail);
        }
    }

    // Login code -> long-lived user token. The Page tokens read with it do not expire.
    public static string ExchangeCode(string code)
    {
        var url = Graph("oauth/access_token") + "?client_id=" + Uri.EscapeDataString(AppId)
            + "&redirect_uri=" + Uri.EscapeDataString(RedirectUri)
            + "&client_secret=" + Uri.EscapeDataString(Setting("AppSecret")) + "&code=" + Uri.EscapeDataString(code);
        var shortLived = Json.Text(Request("GET", url, null, null), "access_token");
        if (shortLived.Length == 0) throw new InvalidOperationException("Facebook did not return a token");
        var longUrl = Graph("oauth/access_token") + "?grant_type=fb_exchange_token&client_id=" + Uri.EscapeDataString(AppId)
            + "&client_secret=" + Uri.EscapeDataString(Setting("AppSecret")) + "&fb_exchange_token=" + Uri.EscapeDataString(shortLived);
        var longLived = Json.Text(Request("GET", longUrl, null, null), "access_token");
        return longLived.Length > 0 ? longLived : shortLived;
    }

    public static List<PageInfo> ListPages(string userToken)
    {
        var list = new List<PageInfo>();
        var res = Request("GET", Graph("me/accounts?fields=id,name,access_token,instagram_business_account{id,username}&limit=50"), userToken, null);
        foreach (var p in Json.List(res, "data"))
        {
            var info = new PageInfo { Id = Json.Text(p, "id"), Name = Json.Text(p, "name"), Token = Json.Text(p, "access_token") };
            if (info.Id.Length == 0 || info.Token.Length == 0) continue;
            var ig = Json.Obj(p, "instagram_business_account");
            if (ig != null)
            {
                info.InstagramId = Json.Text(ig, "id");
                info.InstagramName = Json.Text(ig, "username");
            }
            list.Add(info);
        }
        return list;
    }

    // Makes Meta send this Page's messages and lead-ad events to our webhook
    public static void Subscribe(string pageId, string pageToken)
    {
        var res = Request("POST", Graph(Uri.EscapeDataString(pageId) + "/subscribed_apps"), pageToken,
            "subscribed_fields=" + Uri.EscapeDataString("messages,message_echoes,messaging_postbacks,leadgen"));
        if (Json.Text(res, "success").ToLowerInvariant() != "true") throw new InvalidOperationException("Facebook did not confirm the subscription");
    }

    public static void Unsubscribe(string pageId, string pageToken)
    {
        Request("DELETE", Graph(Uri.EscapeDataString(pageId) + "/subscribed_apps"), pageToken, null);
    }

    // Name of the Page this token belongs to (throws when the token is invalid or revoked)
    public static string Ping(string pageToken)
    {
        return Json.Text(Request("GET", Graph("me?fields=id,name"), pageToken, null), "name");
    }
}
