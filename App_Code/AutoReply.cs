using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

// Instant reply to a brand-new lead by email and WhatsApp / Messenger / Instagram, according to the company's settings
public static class AutoReply
{
    public static readonly string[] Sources = { "facebook", "instagram", "whatsapp", "leadad", "indiamart", "justdial", "tradeindia", "sulekha", "other" };

    public static string SourceLabel(string s)
    {
        switch (s)
        {
            case "facebook": return "Facebook Messenger";
            case "instagram": return "Instagram";
            case "whatsapp": return "WhatsApp";
            case "leadad": return "Facebook Lead Ad";
            default: return Portals.Label(s);
        }
    }

    // Called once, when a lead is created. Sending runs in the background so a slow SMTP / Meta call never delays the webhook.
    public static void Queue(int leadId, string source, string externalId, string name, string phone, string email)
    {
        var tenant = Tenancy.Current;
        if (tenant == null) return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                using (Tenancy.Scope(tenant.Value)) Run(leadId, source, externalId, name, phone, email);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError(ex.ToString()); }
        });
    }

    static bool On(string key) { return CrmSettings.Get(key, "0") == "1"; }

    static bool OffHours()
    {
        if (!On("AutoHoursOn")) return false;
        int offset;
        if (!int.TryParse(CrmSettings.Get("AutoOffset", "330"), out offset)) offset = 330;
        TimeSpan start, end;
        if (!TimeSpan.TryParse(CrmSettings.Get("AutoStart", "09:00"), CultureInfo.InvariantCulture, out start)) start = TimeSpan.FromHours(9);
        if (!TimeSpan.TryParse(CrmSettings.Get("AutoEnd", "18:00"), CultureInfo.InvariantCulture, out end)) end = TimeSpan.FromHours(18);
        var now = DateTime.UtcNow.AddMinutes(offset).TimeOfDay;
        return now < start || now >= end;
    }

    static string Fill(string text, string name)
    {
        return (text ?? "").Replace("{name}", name).Replace("{company}", CrmSettings.BusinessName)
            .Replace("{phone}", CrmSettings.Get("Phone", ""));
    }

    static void Run(int leadId, string source, string externalId, string name, string phone, string email)
    {
        if (!(("," + CrmSettings.Get("AutoSources", "") + ",").Contains("," + source + ","))) return;
        bool off = OffHours();

        // 1. Email, when the lead has an address
        if (On("AutoEmailOn") && (email ?? "").Contains("@"))
        {
            var body = off && CrmSettings.Get("AutoEmailBodyOff", "").Length > 0 ? CrmSettings.Get("AutoEmailBodyOff", "") : CrmSettings.Get("AutoEmailBody", "");
            var subject = Fill(CrmSettings.Get("AutoEmailSubject", "Thank you for your enquiry"), name);
            if (body.Length > 0)
            {
                body = Fill(body, name);
                try { Messaging.Email(email, subject, body); Record(leadId, "Email", email, body, "Sent", ""); }
                catch (Exception ex) { Record(leadId, "Email", email, body, "Failed", ex.Message); }
            }
        }

        // 2. Chat message
        var chat = off && CrmSettings.Get("AutoChatTextOff", "").Length > 0 ? CrmSettings.Get("AutoChatTextOff", "") : CrmSettings.Get("AutoChatText", "");
        var wa = WhatsApp.Normalize(source == "whatsapp" ? externalId : phone);
        if (source == "facebook" || source == "instagram")
        {
            if (On("AutoChatOn") && chat.Length > 0)
            {
                chat = Fill(chat, name);
                try
                {
                    var mid = Meta.Send(source, externalId, chat);
                    Db.Execute("INSERT INTO Messages(LeadId,Direction,Body,Mid) VALUES(@l,'out',@b,@m)", "@l", leadId, "@b", "[Auto reply] " + chat, "@m", string.IsNullOrEmpty(mid) ? null : mid);
                    Record(leadId, source == "facebook" ? "Messenger" : "Instagram", externalId, chat, "Sent", "");
                }
                catch (Exception ex) { Record(leadId, source == "facebook" ? "Messenger" : "Instagram", externalId, chat, "Failed", ex.Message); }
            }
        }
        else if (wa != null)
        {
            if (source == "whatsapp")
            {
                // The customer just wrote to us, so a free-text reply is allowed
                if (On("AutoChatOn") && chat.Length > 0)
                {
                    chat = Fill(chat, name);
                    try
                    {
                        var mid = Meta.SendWhatsAppText(wa, chat);
                        Db.Execute("INSERT INTO Messages(LeadId,Direction,Body,Mid) VALUES(@l,'out',@b,@m)", "@l", leadId, "@b", "[Auto reply] " + chat, "@m", string.IsNullOrEmpty(mid) ? null : mid);
                        Record(leadId, "WhatsApp", wa, chat, "Sent", "");
                    }
                    catch (Exception ex) { Record(leadId, "WhatsApp", wa, chat, "Failed", ex.Message); }
                }
            }
            else if (On("AutoTplOn") && CrmSettings.Get("AutoTemplate", "").Length > 0)
            {
                // First contact from a portal or ad: WhatsApp only allows an approved template
                var tpl = CrmSettings.Get("AutoTemplate", "");
                var lang = CrmSettings.Get("AutoLang", "en");
                var text = "Template " + tpl;
                try
                {
                    var mid = Meta.SendTemplate(wa, tpl, lang, On("AutoTplName") ? name : null);
                    Db.Execute("INSERT INTO Messages(LeadId,Direction,Body,Mid) VALUES(@l,'out',@b,@m)", "@l", leadId, "@b", "[Auto reply] WhatsApp template: " + tpl, "@m", string.IsNullOrEmpty(mid) ? null : mid);
                    Record(leadId, "WhatsApp", wa, text, "Sent", "");
                }
                catch (Exception ex) { Record(leadId, "WhatsApp", wa, text, "Failed", ex.Message); }
            }
        }
    }

    static void Record(int leadId, string channel, string target, string body, string status, string detail)
    {
        try { Messaging.Log(leadId, channel, target, "[Auto] " + body, status, detail, 0); }
        catch (Exception) { }
    }
}
