using System;
using System.Web;

// Writes who did what into AuditLog. It never throws: a logging problem must not break the action.
public static class Audit
{
    static string Cut(string s, int max)
    {
        s = s ?? "";
        return s.Length > max ? s.Substring(0, max) : s;
    }

    public static void Log(int? userId, string userName, string action, string entity, int? entityId, string detail)
    {
        try
        {
            Db.Execute("INSERT INTO AuditLog(UserId,UserName,Action,Entity,EntityId,Detail) VALUES(@u,@n,@a,@e,@i,@d)",
                "@u", userId, "@n", Cut(userName, 100), "@a", Cut(action, 50), "@e", Cut(entity, 50), "@i", entityId, "@d", Cut(detail, 500));
        }
        catch (Exception) { }
    }

    public static void Log(BasePage page, string action, string entity, int? entityId, string detail)
    {
        Log(page.UserId, page.UserName, action, entity, entityId, detail);
    }
}
