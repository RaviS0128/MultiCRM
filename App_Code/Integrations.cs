using System;
using System.Data.SqlClient;

// Shared helpers for connecting a company's Facebook Page / Instagram account / WhatsApp number
public static class Integrations
{
    // Links (or unlinks, when externalId is empty) a channel to the current company. Returns an error text or "".
    // Remembers what Meta sent (inside a company scope); keeps only the latest 100 per company
    public static void RecordEvent(string channel, string summary)
    {
        try
        {
            summary = summary ?? "";
            if (summary.Length > 300) summary = summary.Substring(0, 300);
            Db.Execute("INSERT INTO WebhookEvents(Channel,Summary) VALUES(@c,@s)", "@c", channel, "@s", summary);
            Db.Execute("DELETE FROM WebhookEvents WHERE Id NOT IN (SELECT TOP 100 Id FROM WebhookEvents ORDER BY Id DESC)");
        }
        catch (Exception) { }
    }

    public static string SetChannel(string channel, string label, string externalId)
    {
        externalId = (externalId ?? "").Trim();
        var tenant = Tenancy.Current.Value;
        if (externalId.Length > 100) return label + " ID is too long. ";
        foreach (var ch in externalId)
            if (!char.IsLetterOrDigit(ch) && ch != '_' && ch != '-') return label + " ID may contain letters and digits only. ";
        if (externalId.Length == 0)
        {
            Db.Execute("DELETE FROM TenantChannels WHERE TenantId=@t AND Channel=@c", "@t", tenant, "@c", channel);
            return "";
        }
        if ((int)Db.Scalar("SELECT COUNT(*) FROM TenantChannels WHERE Channel=@c AND ExternalId=@e AND TenantId<>@t",
            "@c", channel, "@e", externalId, "@t", tenant) > 0)
            return label + " is already connected to another company. ";
        try
        {
            Db.Execute(@"DELETE FROM TenantChannels WHERE TenantId=@t AND Channel=@c;
                INSERT INTO TenantChannels(TenantId,Channel,ExternalId) VALUES(@t,@c,@e);", "@t", tenant, "@c", channel, "@e", externalId);
        }
        catch (SqlException ex)
        {
            if (ex.Number == 2601 || ex.Number == 2627) return label + " is already connected to another company. ";
            throw;
        }
        return "";
    }

    public static string Channel(string channel)
    {
        var v = Db.Scalar("SELECT ExternalId FROM TenantChannels WHERE TenantId=@t AND Channel=@c", "@t", Tenancy.Current.Value, "@c", channel);
        return v == null ? "" : (string)v;
    }

    public static string CompanyCode()
    {
        return (string)Db.Scalar("SELECT Code FROM Tenants WHERE Id=@t", "@t", Tenancy.Current.Value);
    }
}
