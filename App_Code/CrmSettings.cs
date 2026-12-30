using System;
using System.Configuration;

// Values from the Settings page are stored in the database
public static class CrmSettings
{
    public static string Get(string name, string fallback)
    {
        var v = Db.Scalar("SELECT Value FROM Settings WHERE Name=@n", "@n", name);
        return v == null ? fallback : (string)v;
    }

    public static void Set(string name, string value)
    {
        Db.Execute(@"UPDATE Settings SET Value=@v WHERE Name=@n;
            IF @@ROWCOUNT=0 INSERT INTO Settings(Name,Value) VALUES(@n,@v);", "@n", name, "@v", value);
    }

    public static string BusinessName
    {
        get { return Get("BusinessName", ConfigurationManager.AppSettings["BusinessName"] ?? "CRM"); }
    }

    // 0 = auto refresh off
    public static int RefreshSeconds
    {
        get
        {
            int s;
            if (!int.TryParse(Get("RefreshSeconds", "15"), out s)) return 15;
            return s <= 0 ? 0 : Math.Max(5, Math.Min(s, 600));
        }
    }
}
