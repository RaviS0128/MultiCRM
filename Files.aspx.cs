using System;
using System.IO;
using System.Web;

public partial class FilesPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        var file = Db.Row("SELECT * FROM Attachments WHERE Id=@i", "@i", QueryId);
        if (file == null) throw new HttpException(404, "File not found");
        LoadLead((int)file["LeadId"]); // permission check
        var path = Path.Combine(Server.MapPath("~/App_Data/uploads"), (string)file["StoredName"]);
        if (!File.Exists(path)) throw new HttpException(404, "File not found");
        Response.Clear();
        Response.ContentType = "application/octet-stream";
        Response.AddHeader("Content-Disposition", "attachment; filename*=UTF-8''" + Uri.EscapeDataString((string)file["FileName"]));
        Response.TransmitFile(path);
        Response.End();
    }
}
