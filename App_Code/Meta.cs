using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

// Facebook Page (Messenger + Lead Ads) and Instagram API calls
public static class Meta
{
    static string Setting(string key) { return (ConfigurationManager.AppSettings[key] ?? "").Trim(); }

    // Facebook / Instagram / WhatsApp credentials belong to each company (Settings > Integrations)
    static string CompanySetting(string key) { return CrmSettings.Get(key, "").Trim(); }

    // Connected with "Connect with Facebook": Instagram messaging goes through the Page token on graph.facebook.com
    static string InstagramHost { get { return CrmSettings.Get("InstagramMode", "") == "facebook" ? "graph.facebook.com" : "graph.instagram.com"; } }

    public static bool DemoMode { get { return Setting("DemoMode").ToLowerInvariant() == "true"; } }

    static string Url(string host, string path) { return "https://" + host + "/" + Setting("GraphVersion") + "/" + path; }

    static Dictionary<string, object> Call(string url, string token, object payload)
    {
        if (token.Length == 0) throw new InvalidOperationException("Access token is missing: add it in Settings > Integrations");
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Headers["Authorization"] = "Bearer " + token;
        req.Timeout = 15000;
        try
        {
            if (payload != null)
            {
                req.Method = "POST";
                req.ContentType = "application/json";
                var bytes = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(payload));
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
                using (var r = new StreamReader(ex.Response.GetResponseStream())) detail = r.ReadToEnd();
            throw new InvalidOperationException("Meta error: " + detail);
        }
    }

    // Sends a message and returns Meta's message id (null in demo mode)
    public static string Send(string source, string to, string text)
    {
        if (DemoMode) return null;
        var recipient = new Dictionary<string, object> { { "id", to } };
        var data = new Dictionary<string, object> {
            { "recipient", recipient },
            { "message", new Dictionary<string, object> { { "text", text } } } };
        Dictionary<string, object> res;
        if (source == "facebook")
        {
            data["messaging_type"] = "RESPONSE";
            res = Call(Url("graph.facebook.com", "me/messages"), CompanySetting("PageAccessToken"), data);
        }
        else
            res = Call(Url(InstagramHost, "me/messages"), CompanySetting("InstagramToken"), data);
        return Json.Text(res, "message_id");
    }

    static string WhatsAppPost(string to, Dictionary<string, object> data)
    {
        if (DemoMode) return null;
        var phoneId = CompanySetting("WhatsAppPhoneNumberId");
        if (phoneId.Length == 0) throw new InvalidOperationException("WhatsApp phone number ID is missing: add it in Settings > Integrations");
        data["messaging_product"] = "whatsapp";
        data["to"] = to;
        var res = Call(Url("graph.facebook.com", Uri.EscapeDataString(phoneId) + "/messages"), CompanySetting("WhatsAppToken"), data);
        foreach (var m in Json.List(res, "messages")) return Json.Text(m, "id");
        throw new InvalidOperationException("WhatsApp did not return a message id");
    }

    public static string SendTemplate(string to, string template, string language, string firstValue)
    {
        var t = new Dictionary<string, object> {
            { "name", template }, { "language", new Dictionary<string, object> { { "code", language } } } };
        if (firstValue != null)
            t["components"] = new object[] { new Dictionary<string, object> {
                { "type", "body" },
                { "parameters", new object[] { new Dictionary<string, object> { { "type", "text" }, { "text", firstValue } } } } } };
        return WhatsAppPost(to, new Dictionary<string, object> { { "type", "template" }, { "template", t } });
    }

    public static string SendWhatsAppText(string to, string text)
    {
        return WhatsAppPost(to, new Dictionary<string, object> {
            { "type", "text" }, { "text", new Dictionary<string, object> { { "body", text } } } });
    }

    // null if no name is found: the lead is still created
    public static string ProfileName(string source, string id)
    {
        if (DemoMode) return null;
        try
        {
            var safe = Uri.EscapeDataString(id);
            if (source == "facebook")
            {
                var f = Call(Url("graph.facebook.com", safe + "?fields=first_name,last_name"), CompanySetting("PageAccessToken"), null);
                var full = (Json.Text(f, "first_name") + " " + Json.Text(f, "last_name")).Trim();
                return full.Length > 0 ? full : null;
            }
            var i = Call(Url(InstagramHost, safe + "?fields=name,username"), CompanySetting("InstagramToken"), null);
            var name = Json.Text(i, "name");
            if (name.Length > 0) return name;
            var user = Json.Text(i, "username");
            return user.Length > 0 ? "@" + user : null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning(ex.Message);
            return null;
        }
    }

    public static Dictionary<string, object> LeadForm(string leadgenId)
    {
        return Call(Url("graph.facebook.com", Uri.EscapeDataString(leadgenId)), CompanySetting("PageAccessToken"), null);
    }
}

public static class Json
{
    public static Dictionary<string, object> Obj(Dictionary<string, object> d, string key)
    {
        object v;
        return d != null && d.TryGetValue(key, out v) ? v as Dictionary<string, object> : null;
    }

    public static string Text(Dictionary<string, object> d, string key)
    {
        object v;
        return d != null && d.TryGetValue(key, out v) && v != null ? Convert.ToString(v) : "";
    }

    public static IEnumerable<Dictionary<string, object>> List(Dictionary<string, object> d, string key)
    {
        object v;
        if (d == null || !d.TryGetValue(key, out v)) yield break;
        var items = v as System.Collections.IEnumerable;
        if (items == null) yield break;
        foreach (var item in items)
        {
            var o = item as Dictionary<string, object>;
            if (o != null) yield return o;
        }
    }
}
