using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Web;

// Email (SMTP) and SMS (provider's HTTP API)
public static class Messaging
{
    static string Setting(string key) { return (ConfigurationManager.AppSettings[key] ?? "").Trim(); }

    public static void Email(string to, string subject, string body)
    {
        Email(to, subject, body, null, null);
    }

    // Same as above, with an optional attachment (for example a PDF)
    public static void Email(string to, string subject, string body, byte[] attachment, string attachmentName)
    {
        if (Meta.DemoMode) return;
        var host = Setting("SmtpHost");
        var from = Setting("SmtpFrom");
        if (host.Length == 0 || from.Length == 0) throw new InvalidOperationException("SMTP settings are missing in Web.config");
        int port;
        if (!int.TryParse(Setting("SmtpPort"), out port)) port = 587;
        using (var mail = new MailMessage(new MailAddress(from, CrmSettings.BusinessName), new MailAddress(to)))
        using (var smtp = new SmtpClient(host, port))
        {
            mail.Subject = subject.Replace("\r", " ").Replace("\n", " ");
            mail.Body = body;
            mail.SubjectEncoding = Encoding.UTF8;
            mail.BodyEncoding = Encoding.UTF8;
            MemoryStream attachmentStream = null;
            if (attachment != null)
            {
                attachmentStream = new MemoryStream(attachment);
                mail.Attachments.Add(new Attachment(attachmentStream, attachmentName ?? "document.pdf", "application/pdf"));
            }
            smtp.EnableSsl = true;
            smtp.UseDefaultCredentials = false;
            smtp.Credentials = new NetworkCredential(Setting("SmtpUser"), Setting("SmtpPassword"));
            smtp.Timeout = 20000;
            try { smtp.Send(mail); }
            finally { if (attachmentStream != null) attachmentStream.Dispose(); }
        }
    }

    // Fills {phone} {message} {templateid}, encoded for the provider's format
    static string Fill(string pattern, string phone, string message, string templateId, bool json)
    {
        Func<string, string> enc = v =>
        {
            if (!json) return Uri.EscapeDataString(v);
            var s = HttpUtility.JavaScriptStringEncode(v);
            return s;
        };
        return pattern.Replace("{phone}", enc(phone)).Replace("{templateid}", enc(templateId)).Replace("{message}", enc(message));
    }

    // Returns the provider's response
    public static string Sms(string phone, string message, string templateId)
    {
        if (Meta.DemoMode) return "demo";
        var url = Setting("SmsUrl");
        if (url.Length == 0) throw new InvalidOperationException("SmsUrl is missing in Web.config");
        var bodyPattern = Setting("SmsBody");
        var json = bodyPattern.StartsWith("{");
        var req = (HttpWebRequest)WebRequest.Create(Fill(url, phone, message, templateId, false));
        req.Timeout = 15000;
        var header = Setting("SmsHeaderName");
        if (header.Length > 0) req.Headers[header] = Setting("SmsHeaderValue");
        try
        {
            if (bodyPattern.Length > 0)
            {
                req.Method = "POST";
                req.ContentType = json ? "application/json" : "application/x-www-form-urlencoded";
                var bytes = Encoding.UTF8.GetBytes(Fill(bodyPattern, phone, message, templateId, json));
                using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            }
            using (var res = req.GetResponse())
            using (var r = new StreamReader(res.GetResponseStream()))
                return r.ReadToEnd();
        }
        catch (WebException ex)
        {
            throw new InvalidOperationException("SMS API error: " + ex.Message);
        }
    }

    public static void Log(object leadId, string channel, string target, string body, string status, string detail, int userId)
    {
        detail = detail ?? "";
        Db.Execute(@"INSERT INTO CommLog(LeadId,Channel,Target,Body,Status,Detail,UserId) VALUES(@l,@c,@t,@b,@s,@d,@u)",
            "@l", leadId, "@c", channel, "@t", target, "@b", body, "@s", status,
            "@d", detail.Length > 500 ? detail.Substring(0, 500) : detail, "@u", userId > 0 ? (object)userId : null);
    }
}
