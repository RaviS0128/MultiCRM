using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;

// InvoiceNew.aspx?id=LEAD  or  ?id=LEAD&quote=QUOTE
public partial class InvoiceNewPage : BasePage
{
    DataRow lead;
    DataRow quote;

    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("billing");
        lead = LoadLead(QueryId);
        int quoteId;
        if (int.TryParse(Request.QueryString["quote"], out quoteId))
        {
            quote = Db.Row("SELECT * FROM Quotes WHERE Id=@q AND LeadId=@l", "@q", quoteId, "@l", lead["Id"]);
            if (quote == null) throw new HttpException(404, "Quotation not found");
        }
    }

    // Fill in the quotation items after the user control has loaded
    protected override void OnLoadComplete(EventArgs e)
    {
        base.OnLoadComplete(e);
        if (IsPostBack) return;
        txtClient.Text = (string)lead["Name"];
        txtDate.Text = Today().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        txtTax.Text = CrmSettings.Get("DefaultTax", "18");
        txtTerms.Text = CrmSettings.Get("DefaultTerms", "");
        if (quote == null) return;
        txtTax.Text = ((decimal)quote["TaxPercent"]).ToString("0.##", CultureInfo.InvariantCulture);
        txtTerms.Text = (string)quote["Terms"];
        var list = new List<LineItem>();
        foreach (DataRow r in Db.Query("SELECT * FROM QuoteItems WHERE QuoteId=@q ORDER BY Id", "@q", quote["Id"]).Rows)
            list.Add(new LineItem { Description = (string)r["Description"], Sac = "", Qty = (decimal)r["Qty"], Rate = (decimal)r["Rate"] });
        items.Bind(list);
    }

    protected void Create(object sender, EventArgs e)
    {
        var lines = items.Read();
        decimal tax;
        DateTime date, due;
        if (txtClient.Text.Trim().Length == 0 || lines == null || !TryNumber(txtTax.Text, out tax) || tax > 100
            || !TryDate(txtDate.Text, out date))
        {
            lblError.Text = "Enter a valid client, date, items (qty, rate) and Tax %.";
            return;
        }
        DateTime? dueDate = null;
        if (TryDate(txtDue.Text, out due)) dueDate = due;
        var id = Billing.Create((int)lead["Id"], quote == null ? (int?)null : (int)quote["Id"], txtClient.Text.Trim(),
            txtAddress.Text.Trim(), txtGstin.Text.Trim().ToUpperInvariant(), date, dueDate, tax, chkInter.Checked,
            txtTerms.Text.Trim(), lines);
        Audit.Log(this, "create", "invoice", id, "Invoice created for " + txtClient.Text.Trim());
        Response.Redirect("Invoice.aspx?id=" + id);
    }
}
