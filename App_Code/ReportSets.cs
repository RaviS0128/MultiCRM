using System;
using System.Collections.Generic;
using System.Data;

// The data sets the report builder can use. Only these fixed expressions ever reach the SQL text; user choices are keys or parameters.
public class ReportCol
{
    public string Key, Label, Expr;
    public ReportCol(string key, string label, string expr) { Key = key; Label = label; Expr = expr; }
}

public class ReportFilter
{
    public string Key, Label, Expr;
    public string[] Options;   // null = list of team members (compared by id)
    public ReportFilter(string key, string label, string expr, string[] options) { Key = key; Label = label; Expr = expr; Options = options; }
}

public class ReportSet
{
    public string Key, Label, Permission, From, Scope, DateExpr, DateLabel, SumLabel, SumExpr, OrderBy;
    public List<ReportCol> Fields = new List<ReportCol>();
    public List<ReportCol> Groups = new List<ReportCol>();
    public List<ReportFilter> Filters = new List<ReportFilter>();
}

public static class ReportSets
{
    const string Paid = "ISNULL((SELECT SUM(Amount) FROM Payments WHERE InvoiceId=i.Id),0)";

    public static List<ReportSet> All()
    {
        var list = new List<ReportSet>();

        var leads = new ReportSet { Key = "leads", Label = "Leads", Permission = "reports",
            From = "Leads l LEFT JOIN Users o ON o.Id=l.OwnerId", Scope = "(@a=1 OR l.OwnerId=@u)",
            DateExpr = "DATEADD(MINUTE,330,l.CreatedAt)", DateLabel = "Created between", SumLabel = "Lead value", SumExpr = "l.Value", OrderBy = "l.Id DESC" };
        leads.Fields.AddRange(new[] {
            new ReportCol("name", "Name", "l.Name"), new ReportCol("phone", "Phone", "l.Phone"), new ReportCol("email", "Email", "l.Email"),
            new ReportCol("service", "Service", "l.Service"), new ReportCol("source", "Source", "l.Source"), new ReportCol("stage", "Stage", "l.Stage"),
            new ReportCol("value", "Value", "l.Value"), new ReportCol("owner", "Owner", "o.Name"),
            new ReportCol("created", "Created", "CONVERT(CHAR(16), DATEADD(MINUTE,330,l.CreatedAt), 120)"),
            new ReportCol("won", "Won on", "CONVERT(CHAR(10), DATEADD(MINUTE,330,l.WonAt), 120)") });
        leads.Groups.AddRange(new[] {
            new ReportCol("stage", "Stage", "l.Stage"), new ReportCol("source", "Source", "l.Source"), new ReportCol("owner", "Owner", "ISNULL(o.Name,'Unassigned')"),
            new ReportCol("service", "Service", "l.Service"), new ReportCol("month", "Month created", "CONVERT(CHAR(7), DATEADD(MINUTE,330,l.CreatedAt), 120)") });
        leads.Filters.Add(new ReportFilter("source", "Source", "l.Source", new[] { "facebook", "instagram", "whatsapp", "leadad", "indiamart", "justdial", "tradeindia", "sulekha", "other", "manual", "import" }));
        leads.Filters.Add(new ReportFilter("stage", "Stage", "l.Stage", LeadService.Stages));
        leads.Filters.Add(new ReportFilter("owner", "Owner", "l.OwnerId", null));
        list.Add(leads);

        var inv = new ReportSet { Key = "invoices", Label = "Invoices", Permission = "billing",
            From = "Invoices i", Scope = "1=1", DateExpr = "i.InvoiceDate", DateLabel = "Invoice date between",
            SumLabel = "Invoice total", SumExpr = "i.Total", OrderBy = "i.Id DESC" };
        var status = "CASE WHEN i.Cancelled=1 THEN 'Cancelled' WHEN " + Paid + ">=i.Total THEN 'Paid' WHEN " + Paid + ">0 THEN 'Partial' ELSE 'Unpaid' END";
        inv.Fields.AddRange(new[] {
            new ReportCol("no", "Invoice no", "i.InvoiceNo"), new ReportCol("client", "Client", "i.ClientName"),
            new ReportCol("date", "Date", "i.InvoiceDate"), new ReportCol("due", "Due date", "i.DueDate"),
            new ReportCol("sub", "Subtotal", "i.SubTotal"), new ReportCol("total", "Total", "i.Total"),
            new ReportCol("paid", "Paid", Paid), new ReportCol("balance", "Balance", "i.Total-" + Paid), new ReportCol("status", "Status", status) });
        inv.Groups.AddRange(new[] {
            new ReportCol("month", "Month", "CONVERT(CHAR(7), i.InvoiceDate, 120)"), new ReportCol("client", "Client", "i.ClientName"), new ReportCol("status", "Status", status) });
        inv.Filters.Add(new ReportFilter("status", "Status", status, new[] { "Paid", "Partial", "Unpaid", "Cancelled" }));
        list.Add(inv);

        var pay = new ReportSet { Key = "payments", Label = "Payments received", Permission = "billing",
            From = "Payments p JOIN Invoices i ON i.Id=p.InvoiceId LEFT JOIN Users u ON u.Id=p.UserId", Scope = "i.Cancelled=0",
            DateExpr = "p.PaidOn", DateLabel = "Paid between", SumLabel = "Amount", SumExpr = "p.Amount", OrderBy = "p.Id DESC" };
        pay.Fields.AddRange(new[] {
            new ReportCol("inv", "Invoice", "i.InvoiceNo"), new ReportCol("client", "Client", "i.ClientName"), new ReportCol("amount", "Amount", "p.Amount"),
            new ReportCol("paidon", "Paid on", "p.PaidOn"), new ReportCol("method", "Method", "p.Method"), new ReportCol("ref", "Reference", "p.Reference"),
            new ReportCol("by", "Recorded by", "u.Name") });
        pay.Groups.AddRange(new[] {
            new ReportCol("method", "Method", "p.Method"), new ReportCol("month", "Month", "CONVERT(CHAR(7), p.PaidOn, 120)"),
            new ReportCol("client", "Client", "i.ClientName"), new ReportCol("by", "Recorded by", "ISNULL(u.Name,'')") });
        list.Add(pay);

        var tk = new ReportSet { Key = "tickets", Label = "Support tickets", Permission = "reports",
            From = "Tickets t JOIN Leads l ON l.Id=t.LeadId LEFT JOIN Users a ON a.Id=t.AssignedTo", Scope = "(@a=1 OR t.AssignedTo=@u OR l.OwnerId=@u)",
            DateExpr = "DATEADD(MINUTE,330,t.CreatedAt)", DateLabel = "Created between", OrderBy = "t.Id DESC" };
        tk.Fields.AddRange(new[] {
            new ReportCol("id", "Ticket", "t.Id"), new ReportCol("subject", "Subject", "t.Subject"), new ReportCol("customer", "Customer", "l.Name"),
            new ReportCol("priority", "Priority", "t.Priority"), new ReportCol("status", "Status", "t.Status"), new ReportCol("assigned", "Assigned to", "a.Name"),
            new ReportCol("created", "Created", "CONVERT(CHAR(16), DATEADD(MINUTE,330,t.CreatedAt), 120)") });
        tk.Groups.AddRange(new[] {
            new ReportCol("status", "Status", "t.Status"), new ReportCol("priority", "Priority", "t.Priority"),
            new ReportCol("assigned", "Assigned to", "ISNULL(a.Name,'Unassigned')"), new ReportCol("month", "Month", "CONVERT(CHAR(7), DATEADD(MINUTE,330,t.CreatedAt), 120)") });
        tk.Filters.Add(new ReportFilter("status", "Status", "t.Status", new[] { "Open", "In Progress", "Resolved", "Closed" }));
        tk.Filters.Add(new ReportFilter("priority", "Priority", "t.Priority", new[] { "Low", "Medium", "High" }));
        list.Add(tk);

        var stock = new ReportSet { Key = "stock", Label = "Stock", Permission = "inventory",
            From = "Products p OUTER APPLY (SELECT ISNULL(SUM(Qty),0) AS Stock FROM StockMovements WHERE ProductId=p.Id) s",
            Scope = "p.Active=1", SumLabel = "Stock value", SumExpr = "s.Stock*p.CostPrice", OrderBy = "p.Name" };
        stock.Fields.AddRange(new[] {
            new ReportCol("sku", "SKU", "p.Sku"), new ReportCol("name", "Product", "p.Name"), new ReportCol("unit", "Unit", "p.Unit"),
            new ReportCol("stock", "In stock", "s.Stock"), new ReportCol("reorder", "Reorder level", "p.ReorderLevel"),
            new ReportCol("sale", "Sale price", "p.SalePrice"), new ReportCol("cost", "Cost price", "p.CostPrice"),
            new ReportCol("value", "Stock value", "s.Stock*p.CostPrice"),
            new ReportCol("low", "Low stock", "CASE WHEN p.Tracked=1 AND s.Stock<=p.ReorderLevel THEN 'Yes' ELSE '' END") });
        stock.Groups.Add(new ReportCol("unit", "Unit", "p.Unit"));
        list.Add(stock);
        return list;
    }

    public static ReportSet Find(string key)
    {
        foreach (var s in All()) if (s.Key == key) return s;
        return null;
    }
}
