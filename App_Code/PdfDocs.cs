using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

// Builds the invoice and quotation PDFs from database rows
public static class PdfDocs
{
    const double Left = 40, Right = 555, Bottom = 790;
    static readonly CultureInfo Money = new CultureInfo("en-IN");

    class Model
    {
        public string Title, Number, Notes, Status;
        public List<string> Seller = new List<string>();
        public List<string> Meta = new List<string>();
        public List<string> BillTo = new List<string>();
        public bool ShowSac;
        public List<LineItem> Items = new List<LineItem>();
        public List<string[]> Totals = new List<string[]>(); // label, value
    }

    static string Rs(decimal v) { return "Rs " + v.ToString("N2", Money); }
    static string Day(object d) { return ((DateTime)d).ToString("dd MMM yyyy", CultureInfo.InvariantCulture); }

    static void Seller(Model m)
    {
        m.Seller.Add(CrmSettings.BusinessName);
        foreach (var line in CrmSettings.Get("Address", "").Replace("\r", "").Split('\n'))
            if (line.Trim().Length > 0) m.Seller.Add(line.Trim());
        var contact = (CrmSettings.Get("Phone", "") + "  " + CrmSettings.Get("Email", "")).Trim();
        if (contact.Length > 0) m.Seller.Add(contact);
        var gstin = CrmSettings.Get("Gstin", "");
        if (gstin.Length > 0) m.Seller.Add("GSTIN: " + gstin);
    }

    public static string InvoiceFileName(int invoiceId)
    {
        var no = (string)Db.Scalar("SELECT InvoiceNo FROM Invoices WHERE Id=@i", "@i", invoiceId);
        var safe = new System.Text.StringBuilder();
        foreach (var ch in no ?? "invoice") safe.Append(char.IsLetterOrDigit(ch) || ch == '-' ? ch : '_');
        return safe + ".pdf";
    }

    public static byte[] Invoice(int invoiceId)
    {
        var inv = Db.Row("SELECT * FROM Invoices WHERE Id=@i", "@i", invoiceId);
        if (inv == null) throw new ArgumentException("Invoice not found");
        var m = new Model();
        var gstin = CrmSettings.Get("Gstin", "");
        m.Title = gstin.Length > 0 ? "TAX INVOICE" : "INVOICE";
        m.Number = (string)inv["InvoiceNo"];
        m.ShowSac = true;
        Seller(m);
        m.Meta.Add("Date: " + Day(inv["InvoiceDate"]));
        if (inv["DueDate"] != DBNull.Value) m.Meta.Add("Due date: " + Day(inv["DueDate"]));
        if ((bool)inv["Cancelled"]) m.Status = "CANCELLED";
        m.BillTo.Add((string)inv["ClientName"]);
        foreach (var line in ((string)inv["ClientAddress"]).Replace("\r", "").Split('\n'))
            if (line.Trim().Length > 0) m.BillTo.Add(line.Trim());
        if (((string)inv["ClientGstin"]).Length > 0) m.BillTo.Add("GSTIN: " + inv["ClientGstin"]);

        foreach (DataRow r in Db.Query("SELECT * FROM InvoiceItems WHERE InvoiceId=@i ORDER BY Id", "@i", invoiceId).Rows)
            m.Items.Add(new LineItem { Description = (string)r["Description"], Sac = (string)r["Sac"],
                Qty = (decimal)r["Qty"], Rate = (decimal)r["Rate"], Amount = (decimal)r["Amount"] });

        var sub = (decimal)inv["SubTotal"];
        var total = (decimal)inv["Total"];
        var tax = total - sub;
        var rate = (decimal)inv["TaxPercent"];
        var paid = (decimal)Db.Scalar("SELECT ISNULL(SUM(Amount),0) FROM Payments WHERE InvoiceId=@i", "@i", invoiceId);
        m.Totals.Add(new[] { "Subtotal", Rs(sub) });
        if ((bool)inv["InterState"]) m.Totals.Add(new[] { "IGST " + rate.ToString("0.##", CultureInfo.InvariantCulture) + "%", Rs(tax) });
        else
        {
            var half = Math.Round(tax / 2, 2);
            var r2 = (rate / 2).ToString("0.##", CultureInfo.InvariantCulture);
            m.Totals.Add(new[] { "CGST " + r2 + "%", Rs(half) });
            m.Totals.Add(new[] { "SGST " + r2 + "%", Rs(tax - half) });
        }
        m.Totals.Add(new[] { "Total", Rs(total) });
        m.Totals.Add(new[] { "Received", Rs(paid) });
        m.Totals.Add(new[] { "Balance due", Rs((bool)inv["Cancelled"] ? 0m : total - paid) });

        var notes = "";
        var bank = CrmSettings.Get("BankDetails", "");
        if (bank.Length > 0) notes += "Bank details\n" + bank + "\n\n";
        if (((string)inv["Terms"]).Length > 0) notes += "Terms\n" + inv["Terms"];
        m.Notes = notes;
        return Render(m);
    }

    public static byte[] Quote(int quoteId)
    {
        var q = Db.Row("SELECT * FROM Quotes WHERE Id=@i", "@i", quoteId);
        if (q == null) throw new ArgumentException("Quotation not found");
        var lead = Db.Row("SELECT * FROM Leads WHERE Id=@i", "@i", q["LeadId"]);
        var m = new Model();
        m.Title = "QUOTATION";
        m.Number = "Q-" + quoteId;
        Seller(m);
        m.Meta.Add("Date: " + Day(((DateTime)q["CreatedAt"]).AddMinutes(330)));
        m.Meta.Add("Status: " + q["Status"]);
        m.BillTo.Add((string)lead["Name"]);
        if (((string)lead["Phone"]).Length > 0) m.BillTo.Add((string)lead["Phone"]);
        if (((string)lead["Email"]).Length > 0) m.BillTo.Add((string)lead["Email"]);
        foreach (DataRow r in Db.Query("SELECT * FROM QuoteItems WHERE QuoteId=@i ORDER BY Id", "@i", quoteId).Rows)
            m.Items.Add(new LineItem { Description = (string)r["Description"], Sac = "", Qty = (decimal)r["Qty"],
                Rate = (decimal)r["Rate"], Amount = (decimal)r["Amount"] });
        var sub = (decimal)q["SubTotal"];
        var total = (decimal)q["Total"];
        m.Totals.Add(new[] { "Subtotal", Rs(sub) });
        m.Totals.Add(new[] { "Tax " + ((decimal)q["TaxPercent"]).ToString("0.##", CultureInfo.InvariantCulture) + "%", Rs(total - sub) });
        m.Totals.Add(new[] { "Total", Rs(total) });
        m.Notes = ((string)q["Terms"]).Length > 0 ? "Terms\n" + q["Terms"] : "";
        return Render(m);
    }

    static void TableHeader(PdfDoc d, double y, bool sac)
    {
        d.FillRect(Left, y, Right - Left, 20, 0.88, 0.9, 0.98);
        d.Text(Left + 6, y + 14, 9, true, "#");
        d.Text(Left + 26, y + 14, 9, true, "Description");
        if (sac) d.Text(335, y + 14, 9, true, "SAC");
        d.TextRight(410, y + 14, 9, true, "Qty");
        d.TextRight(480, y + 14, 9, true, "Rate");
        d.TextRight(Right - 6, y + 14, 9, true, "Amount");
    }

    static byte[] Render(Model m)
    {
        var d = new PdfDoc();
        double y = 52;

        // Header: seller on the left, document title on the right
        for (int i = 0; i < m.Seller.Count; i++)
        {
            if (i == 0) { d.Text(Left, y, 16, true, m.Seller[0]); y += 16; }
            else { d.Text(Left, y, 9, false, m.Seller[i]); y += 12; }
        }
        double ry = 52;
        d.TextRight(Right, ry, 20, true, m.Title); ry += 20;
        d.TextRight(Right, ry, 11, true, m.Number); ry += 15;
        foreach (var line in m.Meta) { d.TextRight(Right, ry, 9, false, line); ry += 12; }
        if (m.Status != null) { d.TextRight(Right, ry + 4, 12, true, m.Status); ry += 18; }
        y = Math.Max(y, ry) + 8;
        d.Line(Left, y, Right, y, 1, 0.6);
        y += 18;

        d.Text(Left, y, 9, true, "BILL TO");
        y += 14;
        foreach (var line in m.BillTo) { d.Text(Left, y, 10, line == m.BillTo[0], line); y += 13; }
        y += 12;

        TableHeader(d, y, m.ShowSac);
        y += 20;
        var descRight = m.ShowSac ? 325 : 380;
        int n = 1;
        foreach (var it in m.Items)
        {
            var lines = PdfDoc.Wrap(it.Description, descRight - (Left + 26), 10, false);
            var height = lines.Count * 13 + 8;
            if (y + height > Bottom - 30)
            {
                d.NewPage();
                y = 50;
                TableHeader(d, y, m.ShowSac);
                y += 20;
            }
            d.Text(Left + 6, y + 14, 10, false, n.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < lines.Count; i++) d.Text(Left + 26, y + 14 + i * 13, 10, false, lines[i]);
            if (m.ShowSac) d.Text(335, y + 14, 10, false, it.Sac);
            d.TextRight(410, y + 14, 10, false, it.Qty.ToString("0.##", CultureInfo.InvariantCulture));
            d.TextRight(480, y + 14, 10, false, it.Rate.ToString("N2", Money));
            d.TextRight(Right - 6, y + 14, 10, false, it.Amount.ToString("N2", Money));
            y += height;
            d.Line(Left, y, Right, y, 0.5, 0.85);
            n++;
        }

        y += 14;
        if (y + m.Totals.Count * 16 + 20 > Bottom) { d.NewPage(); y = 50; }
        foreach (var t in m.Totals)
        {
            var strong = t[0] == "Total" || t[0] == "Balance due";
            d.Text(370, y, strong ? 11 : 10, strong, t[0]);
            d.TextRight(Right - 6, y, strong ? 11 : 10, strong, t[1]);
            y += 16;
        }

        if (!string.IsNullOrEmpty(m.Notes))
        {
            y += 14;
            foreach (var line in PdfDoc.Wrap(m.Notes, Right - Left, 9, false))
            {
                if (y > Bottom) { d.NewPage(); y = 50; }
                d.Text(Left, y, 9, line == "Bank details" || line == "Terms", line);
                y += 12;
            }
        }
        return d.ToBytes();
    }

    // Salary slip of one payroll row
    public static byte[] Payslip(int payrollId)
    {
        var p = Db.Row(@"SELECT r.*, u.Name, e.Designation, e.JoinDate, e.BankAccount FROM Payroll r JOIN Users u ON u.Id=r.UserId
            LEFT JOIN EmployeeProfiles e ON e.UserId=r.UserId WHERE r.Id=@i", "@i", payrollId);
        if (p == null) throw new ArgumentException("Payslip not found");
        var d = new PdfDoc();
        double y = 52;
        d.Text(Left, y, 16, true, CrmSettings.BusinessName); y += 16;
        foreach (var line in CrmSettings.Get("Address", "").Replace("\r", "").Split('\n'))
            if (line.Trim().Length > 0) { d.Text(Left, y, 9, false, line.Trim()); y += 12; }
        d.TextRight(Right, 52, 20, true, "PAYSLIP");
        d.TextRight(Right, 72, 11, true, ((DateTime)p["MonthStart"]).ToString("MMMM yyyy", CultureInfo.InvariantCulture));
        y = Math.Max(y, 90) + 8;
        d.Line(Left, y, Right, y, 1, 0.6);
        y += 20;
        d.Text(Left, y, 10, true, (string)p["Name"]); y += 14;
        if (((string)p["Designation"]).Length > 0) { d.Text(Left, y, 10, false, (string)p["Designation"]); y += 13; }
        if (p["JoinDate"] != DBNull.Value) { d.Text(Left, y, 10, false, "Joined: " + Day(p["JoinDate"])); y += 13; }
        if (((string)p["BankAccount"]).Length > 0) { d.Text(Left, y, 10, false, "Bank account: " + p["BankAccount"]); y += 13; }
        var absent = (decimal)p["AbsentDays"];
        var days = (int)p["DaysInMonth"];
        d.TextRight(Right, y - 26, 10, false, "Days in month: " + days);
        d.TextRight(Right, y - 13, 10, false, "Unpaid days: " + absent.ToString("0.#", CultureInfo.InvariantCulture));
        d.TextRight(Right, y, 10, false, "Paid days: " + (days - absent).ToString("0.#", CultureInfo.InvariantCulture));
        y += 20;

        d.FillRect(Left, y, Right - Left, 20, 0.88, 0.9, 0.98);
        d.Text(Left + 6, y + 14, 9, true, "EARNINGS");
        d.TextRight(Right - 6, y + 14, 9, true, "AMOUNT");
        y += 30;
        Action<string, decimal, bool> row = (label, value, strong) =>
        {
            d.Text(Left + 6, y, strong ? 11 : 10, strong, label);
            d.TextRight(Right - 6, y, strong ? 11 : 10, strong, Rs(value));
            y += 16;
        };
        row("Basic", (decimal)p["Basic"], false);
        row("House rent allowance", (decimal)p["Hra"], false);
        row("Other allowance", (decimal)p["OtherAllowance"], false);
        d.Line(Left, y - 4, Right, y - 4, 0.5, 0.85);
        row("Gross earnings", (decimal)p["Gross"], true);
        y += 10;
        d.FillRect(Left, y, Right - Left, 20, 0.88, 0.9, 0.98);
        d.Text(Left + 6, y + 14, 9, true, "DEDUCTIONS");
        d.TextRight(Right - 6, y + 14, 9, true, "AMOUNT");
        y += 30;
        row("Provident fund", (decimal)p["Pf"], false);
        row("Professional tax", (decimal)p["ProfTax"], false);
        row("Other deductions", (decimal)p["OtherDeduction"], false);
        var ded = (decimal)p["Pf"] + (decimal)p["ProfTax"] + (decimal)p["OtherDeduction"];
        d.Line(Left, y - 4, Right, y - 4, 0.5, 0.85);
        row("Total deductions", ded, true);
        y += 10;
        d.Line(Left, y - 6, Right, y - 6, 1, 0.6);
        row("NET PAY", (decimal)p["Net"], true);
        y += 16;
        d.Text(Left, y, 8, false, "Computer generated payslip. Unpaid days reduce the earnings in proportion to the days in the month.");
        return d.ToBytes();
    }
}
