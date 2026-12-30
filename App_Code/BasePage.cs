using System;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.Security;
using System.Web.UI;

// Base class for every page that requires login
public class BasePage : Page
{
    DataRow user;

    protected override void OnInit(EventArgs e)
    {
        ViewStateUserKey = User.Identity.Name; // CSRF protection
        base.OnInit(e);
        // The company comes from the login cookie. No company (for example a Super Admin cookie) = not a company user.
        var tenant = Tenancy.Current;
        if (tenant == null)
        {
            FormsAuthentication.SignOut();
            Response.Redirect("~/Login.aspx", true);
        }
        if (!Tenancy.IsActive(tenant.Value))
        {
            FormsAuthentication.SignOut();
            Response.Redirect("~/Login.aspx?m=expired", true);
        }
        user = Db.Row("SELECT Id,Name,Role,Permissions,MustChangePassword FROM Users WHERE Email=@e AND Active=1", "@e", User.Identity.Name);
        if (user == null)
        {
            FormsAuthentication.SignOut();
            Response.Redirect("~/Login.aspx", true);
        }
        // A new member with a temporary password must choose their own first
        if ((bool)user["MustChangePassword"] && !Request.Path.EndsWith("/Settings.aspx", StringComparison.OrdinalIgnoreCase))
            Response.Redirect("~/Settings.aspx", true);
    }

    public int UserId { get { return (int)user["Id"]; } }
    public string UserName { get { return (string)user["Name"]; } }
    public bool MustChangePassword { get { return (bool)user["MustChangePassword"]; } }
    public bool IsAdmin { get { return (string)user["Role"] == "admin"; } }

    // Permission keys: leads.all, customers, billing, reports, campaigns, import
    public static readonly string[] PermissionKeys = { "leads.all", "customers", "billing", "reports", "campaigns", "import", "inventory", "payroll" };

    public bool Can(string key)
    {
        if (IsAdmin) return true;
        var list = "," + ((string)user["Permissions"]).Replace(" ", "") + ",";
        return list.IndexOf("," + key + ",", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // Admins and members with "leads.all" see every lead, others only their own
    public bool SeeAll { get { return Can("leads.all"); } }

    protected void RequirePermission(string key)
    {
        if (!Can(key)) throw new HttpException(403, "You do not have permission for this page");
    }

    protected void RequireAdmin()
    {
        if (!IsAdmin) throw new HttpException(403, "Admins only");
    }

    // An agent can see only their own leads
    protected DataRow LoadLead(int id)
    {
        var lead = Db.Row("SELECT * FROM Leads WHERE Id=@id AND (@a=1 OR OwnerId=@u)", "@id", id, "@a", SeeAll, "@u", UserId);
        if (lead == null) throw new HttpException(404, "Lead not found");
        return lead;
    }

    protected int QueryId
    {
        get
        {
            int id;
            if (!int.TryParse(Request.QueryString["id"], out id)) throw new HttpException(404, "Id not found");
            return id;
        }
    }

    static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");

    public static string Local(object utc)
    {
        if (utc == null || utc == DBNull.Value) return "";
        var d = DateTime.SpecifyKind((DateTime)utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(d, India).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture);
    }

    public static bool TryUtc(string input, out DateTime utc)
    {
        DateTime local;
        utc = DateTime.MinValue;
        if (!DateTime.TryParseExact(input, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out local))
            return false;
        utc = TimeZoneInfo.ConvertTimeToUtc(local, India);
        return true;
    }

    public static DateTime Today()
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, India).Date;
    }

    public static bool TryDate(string s, out DateTime d)
    {
        return DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
            && d.Year >= 2000 && d.Year <= 2100;
    }

    public static bool TryNumber(string s, out decimal n)
    {
        return decimal.TryParse((s ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out n)
            && n >= 0 && n <= 1000000000m;
    }
}
