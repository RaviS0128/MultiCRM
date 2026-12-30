<%@ WebHandler Language="C#" Class="LeadHook" %>

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web;

// Receives enquiries pushed by IndiaMART, JustDial and other portals.
// Address: /LeadHook.ashx/COMPANYCODE/PLATFORM/KEY  (the same values may also be sent as ?c= &p= &k=)
public class LeadHook : IHttpHandler
{
    public bool IsReusable { get { return true; } }

    public void ProcessRequest(HttpContext ctx)
    {
        var req = ctx.Request;
        var res = ctx.Response;
        res.ContentType = "application/json";

        string code, platform, key;
        var parts = (req.PathInfo ?? "").Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 3) { code = parts[0]; platform = parts[1]; key = parts[2]; }
        else { code = req.QueryString["c"]; platform = req.QueryString["p"]; key = req.QueryString["k"]; }
        platform = (platform ?? "").ToLowerInvariant();

        // One answer for every kind of mistake, so nobody can probe which company codes exist
        var company = Portals.Valid(platform) ? Tenancy.FindByCode(code) : null;
        if (company == null) { Fail(res, 403); return; }
        if (req.ContentLength > 1000000) { Fail(res, 413); return; }

        try
        {
            using (Tenancy.Scope((int)company["Id"]))
            {
                var stored = CrmSettings.Get("SrcKey_" + platform, "");
                if (stored.Length == 0 || !Security.SameText(key ?? "", stored)) { Fail(res, 403); return; }

                var records = new List<Dictionary<string, string>>();
                string body;
                using (var r = new StreamReader(req.InputStream, Encoding.UTF8)) body = r.ReadToEnd();
                if (body.TrimStart().StartsWith("{") || body.TrimStart().StartsWith("["))
                    records = Portals.Records(body);
                else
                {
                    // Form post or plain GET with the fields in the address
                    var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string k in req.QueryString) if (k != null && !d.ContainsKey(k)) d[k] = (req.QueryString[k] ?? "").Trim();
                    foreach (string k in req.Form) if (k != null && !d.ContainsKey(k)) d[k] = (req.Form[k] ?? "").Trim();
                    d.Remove("c"); d.Remove("p"); d.Remove("k");
                    if (d.Count > 0) records.Add(d);
                }

                foreach (var rec in records) Portals.Process(platform, rec);
            }
            // Any 200 tells IndiaMART the lead was received
            res.Write("{\"CODE\":200,\"STATUS\":\"SUCCESS\"}");
        }
        catch (Exception ex)
        {
            // A 500 makes the portal try again later, so the lead is not lost
            System.Diagnostics.Trace.TraceError(ex.ToString());
            Fail(res, 500);
        }
    }

    static void Fail(HttpResponse res, int status)
    {
        res.StatusCode = status;
        res.Write("{\"CODE\":" + status + ",\"STATUS\":\"FAILED\"}");
    }
}
