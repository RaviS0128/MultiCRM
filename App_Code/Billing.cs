using System;
using System.Collections.Generic;
using System.Data;

public static class Billing
{
    // Invoice, its items and its number are saved in one transaction
    public static int Create(int leadId, int? quoteId, string client, string address, string gstin, DateTime date, DateTime? due,
        decimal tax, bool interState, string terms, IList<LineItem> items)
    {
        decimal sub = 0;
        foreach (var i in items) sub += i.Amount;
        var total = sub + Math.Round(sub * tax / 100, 2);
        var prefix = CrmSettings.Get("InvoicePrefix", "INV-");

        using (var c = Db.Open())
        using (var t = c.BeginTransaction(IsolationLevel.Serializable))
        {
            int seq, id;
            using (var cmd = Db.Command(c, t, "SELECT ISNULL(MAX(Seq),0)+1 FROM Invoices WITH (UPDLOCK, HOLDLOCK)"))
                seq = Convert.ToInt32(cmd.ExecuteScalar());
            using (var cmd = Db.Command(c, t, @"INSERT INTO Invoices(Seq,InvoiceNo,LeadId,QuoteId,ClientName,ClientAddress,ClientGstin,
                InvoiceDate,DueDate,TaxPercent,InterState,SubTotal,Total,Terms)
                VALUES(@seq,@no,@l,@q,@c,@a,@g,@d,@due,@x,@is,@s,@t,@m); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                "@seq", seq, "@no", prefix + seq.ToString("0000"), "@l", leadId, "@q", quoteId, "@c", client, "@a", address,
                "@g", gstin, "@d", date, "@due", due, "@x", tax, "@is", interState, "@s", sub, "@t", total, "@m", terms))
                id = Convert.ToInt32(cmd.ExecuteScalar());
            foreach (var i in items)
                using (var cmd = Db.Command(c, t, @"INSERT INTO InvoiceItems(InvoiceId,Description,Sac,Qty,Rate,Amount)
                    VALUES(@i,@d,@s,@q,@r,@a)", "@i", id, "@d", i.Description, "@s", i.Sac, "@q", i.Qty, "@r", i.Rate, "@a", i.Amount))
                    cmd.ExecuteNonQuery();
            Inventory.OnInvoice(c, t, id, prefix + seq.ToString("0000"), items);
            t.Commit();
            return id;
        }
    }

    // No payment above the balance. false = not recorded
    public static bool AddPayment(int invoiceId, decimal amount, DateTime paidOn, string method, string reference, int userId)
    {
        using (var c = Db.Open())
        using (var t = c.BeginTransaction(IsolationLevel.Serializable))
        {
            decimal balance;
            using (var cmd = Db.Command(c, t, @"SELECT i.Total - ISNULL((SELECT SUM(Amount) FROM Payments WHERE InvoiceId=i.Id),0)
                FROM Invoices i WITH (UPDLOCK) WHERE i.Id=@i AND i.Cancelled=0", "@i", invoiceId))
            {
                var v = cmd.ExecuteScalar();
                if (v == null) return false;
                balance = (decimal)v;
            }
            if (amount <= 0 || amount > balance) return false;
            using (var cmd = Db.Command(c, t, @"INSERT INTO Payments(InvoiceId,Amount,PaidOn,Method,Reference,UserId)
                VALUES(@i,@a,@d,@m,@r,@u)", "@i", invoiceId, "@a", amount, "@d", paidOn, "@m", method, "@r", reference, "@u", userId))
                cmd.ExecuteNonQuery();
            t.Commit();
            return true;
        }
    }

    // Invoice list with paid, balance and status (@a admin, @u user)
    public const string ListSql = @"SELECT x.*, x.Total - x.Paid AS Balance,
        CASE WHEN x.Cancelled=1 THEN 'Cancelled' WHEN x.Paid>=x.Total THEN 'Paid' WHEN x.Paid>0 THEN 'Partial' ELSE 'Unpaid' END AS Status
        FROM (SELECT i.*, ISNULL((SELECT SUM(Amount) FROM Payments p WHERE p.InvoiceId=i.Id),0) AS Paid
              FROM Invoices i JOIN Leads l ON l.Id=i.LeadId WHERE (@a=1 OR l.OwnerId=@u)) x";
}
