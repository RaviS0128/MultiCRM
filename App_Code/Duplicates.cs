using System.Data;

public static class Duplicates
{
    // Other leads with the same phone (last 10 digits) or email
    public static DataTable Find(string phone, string email, int excludeId)
    {
        var digits = WhatsApp.Normalize(phone);
        var tail = digits == null ? "" : digits.Substring(digits.Length - 10);
        return Db.Query(@"SELECT TOP 10 Id,Name,Stage,OwnerId FROM Leads WHERE Id<>@x AND
            ((@t<>'' AND RIGHT(REPLACE(REPLACE(REPLACE(REPLACE(Phone,' ',''),'-',''),'(',''),')',''),10)=@t)
             OR (@e<>'' AND Email=@e))", "@x", excludeId, "@t", tail, "@e", (email ?? "").Trim());
    }
}
