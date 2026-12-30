using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;

public partial class LeadExtras : UserControl
{
    static readonly string[] Allowed = { ".pdf", ".jpg", ".jpeg", ".png", ".docx", ".xlsx" };
    DataRow lead;

    BasePage Me { get { return (BasePage)Page; } }

    protected void Page_Load(object sender, EventArgs e)
    {
        // The lead page has already checked permission; check again here
        lead = Db.Row("SELECT * FROM Leads WHERE Id=@i AND (@a=1 OR OwnerId=@u)",
            "@i", Request.QueryString["id"], "@a", Me.SeeAll, "@u", Me.UserId);
        if (lead == null) throw new HttpException(404, "Lead not found");
        if (IsPostBack) return;

        ddlPriority.SelectedValue = (string)lead["Priority"];
        txtTags.Text = (string)lead["Tags"];
        txtLost.Text = (string)lead["LostReason"];

        // Agents see names of their own duplicate leads only
        var same = Duplicates.Find((string)lead["Phone"], (string)lead["Email"], (int)lead["Id"]);
        if (same.Rows.Count > 0)
        {
            var names = same.Rows.Cast<DataRow>()
                .Where(r => Me.SeeAll || (r["OwnerId"] != DBNull.Value && (int)r["OwnerId"] == Me.UserId))
                .Select(r => HttpUtility.HtmlEncode((string)r["Name"]) + " (<a href='Lead.aspx?id=" + r["Id"] + "'>open</a>)")
                .ToArray();
            lblDuplicate.Visible = true;
            lblDuplicate.Text = "Possible duplicate: " + same.Rows.Count + " other lead(s) have the same phone/email. " + string.Join(", ", names);
        }

        rptFiles.DataSource = Db.Query("SELECT * FROM Attachments WHERE LeadId=@i ORDER BY Id DESC", "@i", lead["Id"]);
        rptFiles.DataBind();
        rptHistory.DataSource = Db.Query("SELECT TOP 50 * FROM Activities WHERE LeadId=@i ORDER BY Id DESC", "@i", lead["Id"]);
        rptHistory.DataBind();
    }

    void Reload() { Response.Redirect("Lead.aspx?id=" + lead["Id"]); }

    protected void Save(object sender, EventArgs e)
    {
        Db.Execute("UPDATE Leads SET Priority=@p, Tags=@t, LostReason=@r, UpdatedAt=SYSUTCDATETIME() WHERE Id=@i",
            "@p", ddlPriority.SelectedValue, "@t", txtTags.Text.Trim(), "@r", txtLost.Text.Trim(), "@i", lead["Id"]);
        Reload();
    }

    protected void Upload(object sender, EventArgs e)
    {
        var name = fu.HasFile ? Path.GetFileName(fu.FileName) : "";
        var ext = Path.GetExtension(name).ToLowerInvariant();
        if (name.Length == 0 || name.Length > 200 || !Allowed.Contains(ext) || fu.PostedFile.ContentLength > 5 * 1024 * 1024)
        {
            lblError.Text = "Choose a supported file type (up to 5 MB).";
            return;
        }
        // App_Data is not served directly over the web; the file name is random too
        var folder = Server.MapPath("~/App_Data/uploads");
        Directory.CreateDirectory(folder);
        var stored = Guid.NewGuid().ToString("N") + ext;
        fu.SaveAs(Path.Combine(folder, stored));
        Db.Execute("INSERT INTO Attachments(LeadId,FileName,StoredName,SizeBytes,UserId) VALUES(@l,@f,@s,@z,@u)",
            "@l", lead["Id"], "@f", name, "@s", stored, "@z", fu.PostedFile.ContentLength, "@u", Me.UserId);
        Reload();
    }
}
