using System;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

public partial class InvoicePage : BasePage
{
    DataRow inv;

    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("billing");
        inv = Db.Row("SELECT * FROM Invoices WHERE Id=@i", "@i", QueryId);
        if (inv == null) throw new HttpException(404, "Invoice not found");
        LoadLead((int)inv["LeadId"]); // permission check
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        var cancelled = (bool)inv["Cancelled"];
        var paid = (decimal)Db.Scalar("SELECT ISNULL(SUM(Amount),0) FROM Payments WHERE InvoiceId=@i", "@i", inv["Id"]);
        var total = (decimal)inv["Total"];
        var sub = (decimal)inv["SubTotal"];
        var tax = total - sub;

        var gstin = CrmSettings.Get("Gstin", "");
        litTitle.Text = (gstin.Length > 0 ? "Tax Invoice " : "Invoice ") + inv["InvoiceNo"] + (cancelled ? " (CANCELLED)" : "");
        litSeller.Text = CrmSettings.BusinessName + "\n" + CrmSettings.Get("Address", "") + "\n"
            + CrmSettings.Get("Phone", "") + " " + CrmSettings.Get("Email", "") + (gstin.Length > 0 ? "\nGSTIN: " + gstin : "");
        litClient.Text = string.Format("Bill to: {0}\n{1}\n{2}\nDate: {3:dd MMM yyyy}{4}",
            inv["ClientName"], inv["ClientAddress"],
            ((string)inv["ClientGstin"]).Length > 0 ? "GSTIN: " + inv["ClientGstin"] : "",
            inv["InvoiceDate"],
            inv["DueDate"] == DBNull.Value ? "" : "\nDue date: " + ((DateTime)inv["DueDate"]).ToString("dd MMM yyyy", CultureInfo.InvariantCulture));

        var rate = (decimal)inv["TaxPercent"];
        var half = Math.Round(tax / 2, 2);
        var taxLines = (bool)inv["InterState"]
            ? string.Format("IGST {0:0.##}%: Rs {1:N2}", rate, tax)
            : string.Format("CGST {0:0.##}%: Rs {1:N2}\nSGST {0:0.##}%: Rs {2:N2}", rate / 2, half, tax - half);
        litTotal.Text = string.Format("Subtotal: Rs {0:N2}\n{1}\nTotal: Rs {2:N2}\nReceived: Rs {3:N2}\nBalance: Rs {4:N2}\n\n{5}\n{6}",
            sub, taxLines, total, paid, cancelled ? 0 : total - paid, CrmSettings.Get("BankDetails", ""), inv["Terms"]);

        gvItems.DataSource = Db.Query("SELECT * FROM InvoiceItems WHERE InvoiceId=@i ORDER BY Id", "@i", inv["Id"]);
        gvItems.DataBind();
        if (!IsPostBack) txtMailTo.Text = (string)Db.Scalar("SELECT Email FROM Leads WHERE Id=@i", "@i", inv["LeadId"]);
        gvPay.Columns[4].Visible = IsAdmin;
        gvPay.DataSource = Db.Query("SELECT * FROM Payments WHERE InvoiceId=@i ORDER BY PaidOn, Id", "@i", inv["Id"]);
        gvPay.DataBind();

        pnlPay.Visible = !cancelled && paid < total;
        btnCancel.Visible = IsAdmin && !cancelled && paid == 0;
        txtPaidOn.Text = Today().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    protected void DownloadPdf(object sender, EventArgs e)
    {
        var bytes = PdfDocs.Invoice((int)inv["Id"]);
        Audit.Log(this, "pdf", "invoice", (int)inv["Id"], "Downloaded PDF of " + inv["InvoiceNo"]);
        Response.Clear();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", "attachment; filename=" + PdfDocs.InvoiceFileName((int)inv["Id"]));
        Response.BinaryWrite(bytes);
        Response.End();
    }

    protected void EmailPdf(object sender, EventArgs e)
    {
        var to = txtMailTo.Text.Trim();
        if (to.IndexOf('@') < 1 || to.Length > 200) { lblError.Text = "Enter a valid client email."; return; }
        var no = (string)inv["InvoiceNo"];
        var subject = CrmSettings.BusinessName + ": Invoice " + no;
        var body = "Hello " + inv["ClientName"] + ",\r\n\r\nPlease find invoice " + no + " attached.\r\n\r\nThank you,\r\n" + CrmSettings.BusinessName;
        var status = Meta.DemoMode ? "Demo" : "Sent";
        var detail = "";
        try { Messaging.Email(to, subject, body, PdfDocs.Invoice((int)inv["Id"]), PdfDocs.InvoiceFileName((int)inv["Id"])); }
        catch (Exception ex) { status = "Failed"; detail = ex.Message; }
        Messaging.Log(inv["LeadId"], "Email", to, subject + " (PDF attached)", status, detail, UserId);
        Audit.Log(this, "email", "invoice", (int)inv["Id"], "Invoice " + no + " emailed to " + to + " (" + status + ")");
        lblError.Text = status == "Failed" ? "Email failed: " + detail : (status == "Demo" ? "Demo mode: nothing was sent." : "Email sent to " + to);
    }

    protected void Pay(object sender, EventArgs e)
    {
        decimal amount;
        DateTime paidOn;
        if (!TryNumber(txtAmount.Text, out amount) || !TryDate(txtPaidOn.Text, out paidOn)
            || !Billing.AddPayment((int)inv["Id"], Math.Round(amount, 2), paidOn, ddlMethod.SelectedValue, txtRef.Text.Trim(), UserId))
        {
            lblError.Text = "Enter a valid date and amount (not more than the balance).";
            return;
        }
        Audit.Log(this, "payment", "invoice", (int)inv["Id"], "Rs " + Math.Round(amount, 2).ToString("N2", CultureInfo.InvariantCulture) + " received on " + inv["InvoiceNo"]);
        Response.Redirect("Invoice.aspx?id=" + inv["Id"]);
    }

    protected void DeletePayment(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "remove") return;
        RequireAdmin();
        var id = (int)gvPay.DataKeys[Convert.ToInt32(e.CommandArgument)].Value;
        Db.Execute("DELETE FROM Payments WHERE Id=@p AND InvoiceId=@i", "@p", id, "@i", inv["Id"]);
        Audit.Log(this, "payment removed", "invoice", (int)inv["Id"], "A payment was removed from " + inv["InvoiceNo"]);
        Response.Redirect("Invoice.aspx?id=" + inv["Id"]);
    }

    protected void CancelInvoice(object sender, EventArgs e)
    {
        RequireAdmin();
        Db.Execute(@"UPDATE Invoices SET Cancelled=1 WHERE Id=@i
            AND NOT EXISTS(SELECT 1 FROM Payments WHERE InvoiceId=@i)", "@i", inv["Id"]);
        if (Convert.ToBoolean(Db.Scalar("SELECT Cancelled FROM Invoices WHERE Id=@i", "@i", inv["Id"])))
            Inventory.RestoreInvoice((int)inv["Id"], UserId);
        Audit.Log(this, "cancel", "invoice", (int)inv["Id"], "Invoice " + inv["InvoiceNo"] + " cancelled");
        Response.Redirect("Invoice.aspx?id=" + inv["Id"]);
    }
}
