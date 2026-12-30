<%@ WebHandler Language="C#" Class="Webhook" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;

public class Webhook : IHttpHandler
{
    public bool IsReusable { get { return true; } }

    public void ProcessRequest(HttpContext ctx)
    {
        var req = ctx.Request;
        var res = ctx.Response;
        res.ContentType = "text/plain";

        // Own-app mode: a company with its own Meta app uses Webhook.ashx?c=COMPANYCODE, with its own verify token and app secret
        int? own = null;
        var companyCode = req.QueryString["c"];
        if (!string.IsNullOrEmpty(companyCode))
        {
            var t = Tenancy.FindByCode(companyCode);
            if (t == null) { res.StatusCode = 403; return; }
            own = (int)t["Id"];
        }

        if (req.HttpMethod == "GET") // Meta's verification request
        {
            string token;
            if (own != null)
                using (Tenancy.Scope(own.Value)) token = CrmSettings.Get("OwnVerifyToken", "");
            else token = ConfigurationManager.AppSettings["VerifyToken"];
            if (!string.IsNullOrEmpty(token) && req.QueryString["hub.mode"] == "subscribe"
                && Security.SameText(req.QueryString["hub.verify_token"] ?? "", token))
                res.Write(req.QueryString["hub.challenge"]);
            else res.StatusCode = 403;
            return;
        }

        byte[] body;
        using (var ms = new MemoryStream())
        {
            req.InputStream.CopyTo(ms);
            body = ms.ToArray();
        }
        bool signed = false;
        if (req.HttpMethod == "POST")
        {
            if (own != null)
            {
                string[] secrets;
                using (Tenancy.Scope(own.Value))
                    secrets = new[] { CrmSettings.Get("OwnAppSecret", ""), CrmSettings.Get("OwnInstagramAppSecret", "") };
                signed = Security.ValidSignature(body, req.Headers["X-Hub-Signature-256"], secrets);
            }
            else signed = Security.ValidSignature(body, req.Headers["X-Hub-Signature-256"]);
        }
        if (!signed)
        {
            res.StatusCode = 403;
            return;
        }

        try
        {
            var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(body));
            var obj = Json.Text(data, "object");
            foreach (var entry in Json.List(data, "entry"))
            {
                // Each event belongs to one company: the owner of that Page / Instagram account / WhatsApp number
                if (obj == "page")
                {
                    var tenant = Resolve(own, "facebook", Json.Text(entry, "id"));
                    if (tenant == null) { Unknown("facebook", Json.Text(entry, "id")); continue; }
                    using (Tenancy.Scope(tenant.Value))
                    {
                        foreach (var m in Json.List(entry, "messaging")) Message("facebook", m);
                        foreach (var change in Json.List(entry, "changes"))
                            if (Json.Text(change, "field") == "leadgen") LeadAd(Json.Obj(change, "value"));
                    }
                }
                else if (obj == "whatsapp_business_account")
                {
                    foreach (var change in Json.List(entry, "changes"))
                    {
                        var value = Json.Obj(change, "value");
                        var phoneId = Json.Text(Json.Obj(value, "metadata"), "phone_number_id");
                        var tenant = Resolve(own, "whatsapp", phoneId);
                        if (tenant == null) { Unknown("whatsapp", phoneId); continue; }
                        using (Tenancy.Scope(tenant.Value)) WhatsAppChange(value);
                    }
                }
                else if (obj == "instagram")
                {
                    var tenant = Resolve(own, "instagram", Json.Text(entry, "id"));
                    if (tenant == null) { Unknown("instagram", Json.Text(entry, "id")); continue; }
                    using (Tenancy.Scope(tenant.Value))
                        foreach (var m in Json.List(entry, "messaging")) Message("instagram", m);
                }
            }
            res.Write("ok");
        }
        catch (Exception ex)
        {
            // On a 500 response Meta retries, so the lead is not lost
            System.Diagnostics.Trace.TraceError(ex.ToString());
            res.StatusCode = 500;
        }
    }

    static int? Resolve(int? own, string channel, string id)
    {
        return own ?? Tenancy.FromChannel(channel, id);
    }

    // Not connected to any company (or the company is switched off): ignore, and answer 200 so Meta does not retry forever
    static void Unknown(string channel, string id)
    {
        System.Diagnostics.Trace.TraceWarning("Webhook event for unknown " + channel + " id " + id);
        Tenancy.Log("webhook", "unknown-id", null, channel + " id " + id);
    }

    static void Message(string source, Dictionary<string, object> m)
    {
        var msg = Json.Obj(m, "message");
        if (msg == null || Json.Text(msg, "is_deleted") == "True") return;
        bool echo = Json.Text(msg, "is_echo") == "True";
        var contact = Json.Text(Json.Obj(m, echo ? "recipient" : "sender"), "id");
        if (contact.Length == 0) return;
        var text = Json.Text(msg, "text");
        if (text.Length == 0) text = "[attachment]";
        var mid = Json.Text(msg, "mid");
        bool seen = mid.Length > 0 && LeadService.Exists(mid); // a retry of an event we already handled
        var known = Db.Row("SELECT Id FROM Leads WHERE Source=@s AND ExternalId=@e", "@s", source, "@e", contact);
        var name = known == null && !echo ? Meta.ProfileName(source, contact) : null;
        LeadService.Ingest(source, contact, Json.Text(msg, "mid"), text, !echo, name, "", "");
        Integrations.RecordEvent(source, echo ? "Reply sent from the Page (echo)" : "Message received: " + text);
        if (!echo && !seen) AiAgent.OnInbound(source, contact);
    }

    static void WhatsAppChange(Dictionary<string, object> value)
    {
        var names = new Dictionary<string, string>();
        foreach (var c in Json.List(value, "contacts"))
            names[Json.Text(c, "wa_id")] = Json.Text(Json.Obj(c, "profile"), "name");
        foreach (var m in Json.List(value, "messages"))
        {
            var from = Json.Text(m, "from");
            var type = Json.Text(m, "type");
            if (from.Length == 0 || type == "reaction" || type == "system") continue;
            var text = type == "text" ? Json.Text(Json.Obj(m, "text"), "body")
                : type == "button" ? Json.Text(Json.Obj(m, "button"), "text") : "[" + type + "]";
            string name;
            names.TryGetValue(from, out name);
            bool seen = Json.Text(m, "id").Length > 0 && LeadService.Exists(Json.Text(m, "id"));
            WhatsApp.Inbound(from, Json.Text(m, "id"), text, name);
            Integrations.RecordEvent("whatsapp", "Message received: " + text);
            if (!seen) AiAgent.OnInbound("whatsapp", from);
        }
        foreach (var s in Json.List(value, "statuses"))
        {
            var error = "";
            foreach (var x in Json.List(s, "errors")) error = Json.Text(x, "title");
            WhatsApp.Status(Json.Text(s, "id"), Json.Text(s, "status"), error);
        }
    }

    static void LeadAd(Dictionary<string, object> value)
    {
        var id = Json.Text(value, "leadgen_id");
        if (id.Length == 0 || LeadService.Exists("leadgen:" + id)) return;

        var form = Meta.DemoMode ? value : Meta.LeadForm(id); // in demo mode the test data comes inside the webhook
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in Json.List(form, "field_data"))
        {
            object v;
            var values = f.TryGetValue("values", out v) ? v as System.Collections.IEnumerable : null;
            if (values != null)
                fields[Json.Text(f, "name")] = string.Join(", ", values.Cast<object>().Select(x => Convert.ToString(x)));
        }
        string name, phone, email;
        fields.TryGetValue("full_name", out name);
        fields.TryGetValue("phone_number", out phone);
        fields.TryGetValue("email", out email);
        var summary = "Facebook Lead Ad form:\n" + string.Join("\n", fields.Select(p => p.Key + ": " + p.Value));
        LeadService.Ingest("leadad", id, "leadgen:" + id, summary, true, name, phone, email);
        Integrations.RecordEvent("leadad", "Lead ad form received: " + (name ?? phone ?? email ?? id));
    }
}
