using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Security;

// Knows which company (tenant) the current request or background job works for.
// Db.Open() tells SQL Server this company on every connection; row-level security does the rest.
public static class Tenancy
{
    [ThreadStatic]
    static int? forced;

    const string ItemKey = "TenantId";

    // The company for this thread: an explicit scope first, then the signed-in user's company
    public static int? Current
    {
        get
        {
            if (forced.HasValue) return forced;
            var ctx = HttpContext.Current;
            if (ctx != null && ctx.Items.Contains(ItemKey)) return (int)ctx.Items[ItemKey];
            return null;
        }
    }

    // For the current web request (login pages choose the company this way)
    public static void Use(int tenantId)
    {
        var ctx = HttpContext.Current;
        if (ctx == null) throw new InvalidOperationException("No web request");
        ctx.Items[ItemKey] = tenantId;
    }

    // For background work and webhooks: using (Tenancy.Scope(id)) { ... }
    public static IDisposable Scope(int tenantId)
    {
        return new ScopeHolder(tenantId);
    }

    class ScopeHolder : IDisposable
    {
        readonly int? previous;
        public ScopeHolder(int tenantId)
        {
            previous = forced;
            forced = tenantId;
        }
        public void Dispose() { forced = previous; }
    }

    const string ActiveSql = "Active=1 AND (ExpiresOn IS NULL OR ExpiresOn >= CAST(SYSUTCDATETIME() AS DATE))";

    // Active, not expired company with this code; null otherwise
    public static DataRow FindByCode(string code)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        if (code.Length == 0 || code.Length > 20) return null;
        return Db.Row("SELECT Id, CompanyName FROM Tenants WHERE Code=@c AND " + ActiveSql, "@c", code);
    }

    public static bool IsActive(int tenantId)
    {
        return Db.Row("SELECT Id FROM Tenants WHERE Id=@t AND " + ActiveSql, "@t", tenantId) != null;
    }

    // Company that owns a Facebook Page / Instagram account / WhatsApp number; null if unknown or switched off
    public static int? FromChannel(string channel, string externalId)
    {
        if (string.IsNullOrEmpty(externalId)) return null;
        var row = Db.Row(@"SELECT c.TenantId FROM TenantChannels c JOIN Tenants t ON t.Id=c.TenantId
            WHERE c.Channel=@c AND c.ExternalId=@e AND t.Active=1 AND (t.ExpiresOn IS NULL OR t.ExpiresOn >= CAST(SYSUTCDATETIME() AS DATE))",
            "@c", channel, "@e", externalId);
        return row == null ? (int?)null : (int)row["TenantId"];
    }

    const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    const string PasswordAlphabet = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    static string Random(string alphabet, int length)
    {
        var bytes = new byte[length];
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(bytes);
        var sb = new StringBuilder(length);
        // 256 is a multiple of 32 but not of 56, so reject values that would bias the choice
        int limit = 256 - (256 % alphabet.Length);
        var buffer = new byte[1];
        foreach (var b in bytes)
        {
            var v = b;
            while (v >= limit)
            {
                using (var r = RandomNumberGenerator.Create()) r.GetBytes(buffer);
                v = buffer[0];
            }
            sb.Append(alphabet[v % alphabet.Length]);
        }
        return sb.ToString();
    }

    // Example: ACME-K7Q2XM (letters of the company name + 6 random characters), unique
    public static string NewCode(string companyName)
    {
        var prefix = new StringBuilder();
        foreach (var ch in (companyName ?? "").ToUpperInvariant())
            if (ch >= 'A' && ch <= 'Z' && prefix.Length < 4) prefix.Append(ch);
        while (prefix.Length < 3) prefix.Append('C');
        for (int attempt = 0; attempt < 20; attempt++)
        {
            var code = prefix + "-" + Random(CodeAlphabet, 6);
            if ((int)Db.Scalar("SELECT COUNT(*) FROM Tenants WHERE Code=@c", "@c", code) == 0) return code;
        }
        throw new InvalidOperationException("Could not generate a unique company code");
    }

    public static string NewPassword()
    {
        return Random(PasswordAlphabet, 10);
    }

    // Signs in with the company (or "super") stored inside the encrypted cookie
    public static void SignIn(string email, string userData)
    {
        var ctx = HttpContext.Current;
        var now = DateTime.Now;
        var ticket = new FormsAuthenticationTicket(1, email, now, now.Add(FormsAuthentication.Timeout), false, userData, FormsAuthentication.FormsCookiePath);
        var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket))
        {
            HttpOnly = true,
            Secure = FormsAuthentication.RequireSSL,
            Path = FormsAuthentication.FormsCookiePath,
            SameSite = SameSiteMode.Lax
        };
        ctx.Response.Cookies.Add(cookie);
    }

    public static void Log(string who, string action, int? tenantId, string detail)
    {
        try
        {
            Db.Execute("INSERT INTO PlatformLog(Who,Action,TenantId,Detail) VALUES(@w,@a,@t,@d)",
                "@w", who ?? "", "@a", action, "@t", tenantId, "@d", (detail ?? "").Length > 500 ? detail.Substring(0, 500) : (detail ?? ""));
        }
        catch (Exception) { }
    }
}
