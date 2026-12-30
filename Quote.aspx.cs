using System;
using System.Data;
using System.Web;

public partial class QuotePage : BasePage
{
    DataRow quote;

    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("billing");
        quote = Db.Row("SELECT * FROM Quotes WHERE Id=@i", "@i", QueryId);
        if (quote == null) throw new HttpException(404, "Quotation not found");
        var lead = LoadLead((int)quote["LeadId"]); // permission check
        lnkInvoice.NavigateUrl = "InvoiceNew.aspx?id=" + lead["Id"] + "&quote=" + quote["Id"];
        if (IsPostBack) return;

        ddlStatus.SelectedValue = (string)quote["Status"];
        txtMailTo.Text = (string)lead["Email"];
        litHead.Text = string.Format("Quotation Q-{0}\nDate: {1}\nClient: {2} {3} {4}",
            quote["Id"], Local(quote["CreatedAt"]), lead["Name"], lead["Phone"], lead["Email"]);
        litTotal.Text = string.Format("Subtotal: Rs {0:N2}\nTax {1:0.##}%: Rs {2:N2}\nTotal: Rs {3:N2}\n\n{4}",
            quote["SubTotal"], quote["TaxPercent"], (decimal)quote["Total"] - (decimal)quote["SubTotal"], quote["Total"], quote["Terms"]);
        gvItems.DataSource = Db.Query("SELECT * FROM QuoteItems WHERE QuoteId=@i ORDER BY Id", "@i", quote["Id"]);
        gvItems.DataBind();
    }

    protected void DownloadPdf(object sender, EventArgs e)
    {
        var bytes = PdfDocs.Quote((int)quote["Id"]);
        Audit.Log(this, "pdf", "quote", (int)quote["Id"], "Downloaded PDF of Q-" + quote["Id"]);
        Response.Clear();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", "attachment; filename=Quotation-Q-" + quote["Id"] + ".pdf");
        Response.BinaryWrite(bytes);
        Response.End();
    }

    protected void EmailPdf(object sender, EventArgs e)
    {
        var to = txtMailTo.Text.Trim();
        if (to.IndexOf('@') < 1 || to.Length > 200) { lblError.Text = "Enter a valid client email."; return; }
        var subject = CrmSettings.BusinessName + ": Quotation Q-" + quote["Id"];
        var body = "Hello,\r\n\r\nPlease find quotation Q-" + quote["Id"] + " attached.\r\n\r\nThank you,\r\n" + CrmSettings.BusinessName;
        var status = Meta.DemoMode ? "Demo" : "Sent";
        var detail = "";
        try { Messaging.Email(to, subject, body, PdfDocs.Quote((int)quote["Id"]), "Quotation-Q-" + quote["Id"] + ".pdf"); }
        catch (Exception ex) { status = "Failed"; detail = ex.Message; }
        Messaging.Log(quote["LeadId"], "Email", to, subject + " (PDF attached)", status, detail, UserId);
        Audit.Log(this, "email", "quote", (int)quote["Id"], "Quotation Q-" + quote["Id"] + " emailed to " + to + " (" + status + ")");
        lblError.Text = status == "Failed" ? "Email failed: " + detail : (status == "Demo" ? "Demo mode: nothing was sent." : "Email sent to " + to);
    }

    protected void SaveStatus(object sender, EventArgs e)
    {
        var status = ddlStatus.SelectedValue;
        Db.Execute("UPDATE Quotes SET Status=@s WHERE Id=@i", "@s", status, "@i", quote["Id"]);
        if (status == "Accepted")
            Db.Execute("UPDATE Leads SET Stage='Won', Value=@v, UpdatedAt=SYSUTCDATETIME() WHERE Id=@i",
                "@v", quote["Total"], "@i", quote["LeadId"]);
        else if (status == "Sent")
            Db.Execute(@"UPDATE Leads SET Stage='Proposal Sent', Value=@v, UpdatedAt=SYSUTCDATETIME()
                WHERE Id=@i AND Stage IN ('New','Contacted','Qualified')", "@v", quote["Total"], "@i", quote["LeadId"]);
        Audit.Log(this, "status", "quote", (int)quote["Id"], "Quotation Q-" + quote["Id"] + " set to " + status);
        Response.Redirect("Quote.aspx?id=" + quote["Id"]);
    }
}
