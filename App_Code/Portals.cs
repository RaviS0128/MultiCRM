using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

// Enquiries from business portals (IndiaMART, JustDial ...) become new leads of one company
public static class Portals
{
    public static readonly string[] Platforms = { "indiamart", "justdial", "tradeindia", "sulekha", "other" };

    public static string Label(string platform)
    {
        switch (platform)
        {
            case "indiamart": return "IndiaMART";
            case "justdial": return "JustDial";
            case "tradeindia": return "TradeIndia";
            case "sulekha": return "Sulekha";
            default: return "Other portal";
        }
    }

    public static bool Valid(string platform) { return Array.IndexOf(Platforms, platform ?? "") >= 0; }

    // Secret part of the company's webhook address for this portal (created on first use)
    public static string Key(string platform)
    {
        var key = CrmSettings.Get("SrcKey_" + platform, "");
        if (key.Length == 0) key = ResetKey(platform);
        return key;
    }

    public static string ResetKey(string platform)
    {
        var key = Security.NewToken().Substring(0, 32);
        CrmSettings.Set("SrcKey_" + platform, key);
        return key;
    }

    public static string Url(string platform)
    {
        var site = MetaConnect.SiteUrl;
        if (site.Length == 0) return "";
        return site + "/LeadHook.ashx/" + Integrations.CompanyCode() + "/" + platform + "/" + Key(platform);
    }

    // ---------- reading the data a portal sends ----------

    static void Flat(object v, Dictionary<string, string> d, string key)
    {
        var dict = v as Dictionary<string, object>;
        if (dict != null)
        {
            foreach (var p in dict) Flat(p.Value, d, p.Key);
            return;
        }
        string s = v as string;
        if (s == null && v is IEnumerable)
        {
            var parts = new List<string>();
            foreach (var x in (IEnumerable)v) parts.Add(Convert.ToString(x, CultureInfo.InvariantCulture));
            s = string.Join(", ", parts);
        }
        else if (s == null && v != null) s = Convert.ToString(v, CultureInfo.InvariantCulture);
        if (key != null && !string.IsNullOrWhiteSpace(s) && !d.ContainsKey(key)) d[key] = s.Trim();
    }

    // JSON body: one lead, a list of leads, or IndiaMART's {"CODE":200,"RESPONSE":{...}} wrapper
    public static List<Dictionary<string, string>> Records(string json)
    {
        var list = new List<Dictionary<string, string>>();
        var root = new JavaScriptSerializer().DeserializeObject(json);
        object inner = root;
        var rd = root as Dictionary<string, object>;
        object r;
        if (rd != null && rd.TryGetValue("RESPONSE", out r) && r != null) inner = r;
        if (inner is IEnumerable && !(inner is string) && !(inner is Dictionary<string, object>))
        {
            foreach (var item in (IEnumerable)inner)
            {
                var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                Flat(item, d, null);
                if (d.Count > 0) list.Add(d);
            }
        }
        else
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Flat(inner, d, null);
            if (d.Count > 0) list.Add(d);
        }
        return list;
    }

    static string First(Dictionary<string, string> f, params string[] names)
    {
        foreach (var n in names)
        {
            string v;
            if (f.TryGetValue(n, out v) && v.Length > 0) return v;
        }
        return "";
    }

    static string Cut(string s, int max) { return s.Length > max ? s.Substring(0, max) : s; }

    static readonly string[] IdKeys = { "UNIQUE_QUERY_ID", "query_id", "queryid", "lead_id", "leadid", "id" };
    static readonly string[] NameKeys = { "SENDER_NAME", "name", "full_name", "fullname", "customer_name", "contact_name", "caller_name", "party_name" };
    static readonly string[] PhoneKeys = { "SENDER_MOBILE", "mobile", "mobile_number", "phone", "phone_number", "contact", "contact_number", "caller_number", "callerphone", "SENDER_PHONE", "SENDER_MOBILE_ALT" };
    static readonly string[] EmailKeys = { "SENDER_EMAIL", "email", "email_id", "emailid", "SENDER_EMAIL_ALT" };
    static readonly string[] MessageKeys = { "QUERY_MESSAGE", "message", "query", "requirement", "description", "enquiry", "remarks", "comments" };
    static readonly string[] ServiceKeys = { "QUERY_PRODUCT_NAME", "SUBJECT", "QUERY_MCAT_NAME", "product", "product_name", "category", "service", "subject" };
    static readonly string[] SkipKeys = { "CODE", "STATUS", "key", "k", "c", "p" };

    static string QueryType(string t)
    {
        switch ((t ?? "").ToUpperInvariant())
        {
            case "W": return "Direct enquiry";
            case "B": return "Buy lead";
            case "P": return "Phone call";
            case "BIZ": return "Catalog view";
            case "WA": return "WhatsApp";
            default: return t;
        }
    }

    // Creates (or adds a message to) the lead for one enquiry. Must run inside the company's scope.
    public static string Process(string platform, Dictionary<string, string> f)
    {
        var id = First(f, IdKeys);
        var name = First(f, NameKeys);
        var phone = First(f, PhoneKeys);
        var email = First(f, EmailKeys);
        var message = First(f, MessageKeys);
        var service = First(f, ServiceKeys);

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length > 10) digits = digits.Substring(digits.Length - 10);
        // The same person enquiring again lands on the same lead
        var externalId = digits.Length >= 7 ? digits : email.Length > 0 ? email.ToLowerInvariant() : id.Length > 0 ? "q" + id : "";
        if (externalId.Length == 0) return "ignored (no phone, email or id)";
        if (name.Length == 0) name = phone.Length > 0 ? phone : email.Length > 0 ? email : Label(platform) + " enquiry";

        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in IdKeys.Concat(NameKeys).Concat(PhoneKeys).Concat(EmailKeys).Concat(MessageKeys).Concat(ServiceKeys).Concat(SkipKeys)) used.Add(k);

        var sb = new StringBuilder();
        sb.Append(Label(platform)).Append(" enquiry");
        string type;
        if (f.TryGetValue("QUERY_TYPE", out type)) sb.Append(" (").Append(QueryType(type)).Append(")");
        sb.Append("\n");
        if (service.Length > 0) sb.Append("Product / subject: ").Append(Cut(service, 300)).Append("\n");
        if (message.Length > 0) sb.Append(Cut(message, 2000)).Append("\n");
        int lines = 0;
        foreach (var p in f)
        {
            if (used.Contains(p.Key) || p.Key.Equals("QUERY_TYPE", StringComparison.OrdinalIgnoreCase)) continue;
            if (++lines > 40) break;
            sb.Append(p.Key).Append(": ").Append(Cut(p.Value, 300)).Append("\n");
        }
        var body = sb.ToString().TrimEnd();
        var mid = platform + ":" + (id.Length > 0 ? id : Security.Sha256Hex(externalId + body));

        LeadService.Ingest(platform, Cut(externalId, 100), Cut(mid, 300), body, true, name, phone, email);
        if (service.Length > 0)
            Db.Execute("UPDATE Leads SET Service=@s WHERE Source=@p AND ExternalId=@e AND Service=''",
                "@s", Cut(service, 200), "@p", platform, "@e", Cut(externalId, 100));
        Integrations.RecordEvent(platform, "Lead received: " + name + (service.Length > 0 ? " - " + Cut(service, 80) : ""));
        return "ok";
    }

    // ---------- IndiaMART Pull API (fallback to the live Push webhook) ----------

    const string PullEndpoint = "https://mapi.indiamart.com/wservce/crm/crmListing/v2/";
    static DateTime lastRun = DateTime.MinValue;
    static readonly object gate = new object();

    // Runs from the background timer: each company with a Pull key is fetched about every 12 minutes
    public static void PullAll()
    {
        lock (gate)
        {
            if ((DateTime.UtcNow - lastRun).TotalSeconds < 60) return;
            lastRun = DateTime.UtcNow;
        }
        try
        {
            foreach (DataRow t in Db.Query("SELECT Id FROM Tenants WHERE Active=1").Rows)
            {
                var id = (int)t["Id"];
                if (!Tenancy.IsActive(id)) continue;
                try
                {
                    using (Tenancy.Scope(id))
                    {
                        if (CrmSettings.Get("IndiaMartPullKey", "").Length == 0) continue;
                        if ((DateTime.UtcNow - Stamp("IndiaMartLastTry")).TotalMinutes < 12) continue;
                        Pull();
                    }
                }
                catch (Exception) { }
            }
        }
        catch (Exception) { }
    }

    static DateTime Stamp(string name)
    {
        long ticks;
        return long.TryParse(CrmSettings.Get(name, ""), out ticks) && ticks > 0 ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.MinValue;
    }

    // Fetches new IndiaMART leads for the current company; returns a message for the screen
    public static string Pull()
    {
        var key = CrmSettings.Get("IndiaMartPullKey", "");
        if (key.Length == 0) return "Save your IndiaMART Pull API key first.";
        var now = DateTime.UtcNow;
        if ((now - Stamp("IndiaMartLastTry")).TotalMinutes < 5) return "IndiaMART allows one request every 5 minutes. Please wait and try again.";
        CrmSettings.Set("IndiaMartLastTry", now.Ticks.ToString());

        var last = Stamp("IndiaMartLastPull");
        var start = last == DateTime.MinValue ? now.AddHours(-24) : last.AddMinutes(-5);
        if (now - start > TimeSpan.FromDays(6.5)) start = now.AddDays(-6.5);
        Func<DateTime, string> ist = d => Uri.EscapeDataString(d.AddMinutes(330).ToString("dd-MM-yyyyHH:mm:ss", CultureInfo.InvariantCulture));
        var url = PullEndpoint + "?glusr_crm_key=" + Uri.EscapeDataString(key) + "&start_time=" + ist(start) + "&end_time=" + ist(now);

        string text;
        try { text = Get(url); }
        catch (Exception ex) { return Remember("Could not reach IndiaMART: " + ex.Message); }

        Dictionary<string, object> res;
        try { res = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text); }
        catch (Exception) { return Remember("IndiaMART sent an answer that could not be read."); }
        var code = Json.Text(res, "CODE");
        if (code != "200")
            return Remember("IndiaMART answered: " + Cut(Json.Text(res, "MESSAGE").Length > 0 ? Json.Text(res, "MESSAGE") : text, 200));

        int added = 0;
        foreach (var rec in Records(text))
            if (Process("indiamart", rec) == "ok") added++;
        CrmSettings.Set("IndiaMartLastPull", now.Ticks.ToString());
        return Remember("Last fetch " + DateTime.UtcNow.AddMinutes(330).ToString("dd MMM HH:mm", CultureInfo.InvariantCulture) + " IST: " + added + " enquiries checked.");
    }

    static string Remember(string message)
    {
        CrmSettings.Set("IndiaMartPullStatus", message);
        return message;
    }

    static string Get(string url)
    {
        System.Net.ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Timeout = 30000;
        try
        {
            using (var res = req.GetResponse())
            using (var r = new StreamReader(res.GetResponseStream(), Encoding.UTF8))
                return r.ReadToEnd();
        }
        catch (WebException ex)
        {
            if (ex.Response == null) throw;
            using (var r = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                return r.ReadToEnd();
        }
    }
}
