using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

// Stock = the sum of all movements of a product. Purchases and opening stock add, invoices take away.
public static class Inventory
{
    public const string StockSql = "ISNULL((SELECT SUM(Qty) FROM StockMovements WHERE ProductId=p.Id),0)";

    // null = created, otherwise the reason it was not
    public static string CreateProduct(string sku, string name, string unit, string hsn, decimal sale, decimal cost, decimal reorder, decimal opening, int? userId)
    {
        sku = (sku ?? "").Trim();
        name = (name ?? "").Trim();
        if (name.Length == 0) return "Enter the product name.";
        if (name.Length > 200 || sku.Length > 40) return "Name or SKU is too long.";
        if (Db.Row("SELECT Id FROM Products WHERE Name=@n OR (@s<>'' AND Sku=@s)", "@n", name, "@s", sku) != null)
            return "A product with this name or SKU already exists.";
        var id = Convert.ToInt32(Db.Scalar(@"INSERT INTO Products(Sku,Name,Unit,Hsn,SalePrice,CostPrice,ReorderLevel) VALUES(@s,@n,@u,@h,@sp,@cp,@r);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", "@s", sku, "@n", name, "@u", string.IsNullOrWhiteSpace(unit) ? "pcs" : unit.Trim(),
            "@h", (hsn ?? "").Trim(), "@sp", sale, "@cp", cost, "@r", reorder));
        if (opening != 0) Move(id, opening, "opening", null, null, "Opening stock", userId);
        return null;
    }

    public static void Move(int productId, decimal qty, string kind, string refType, int? refId, string note, int? userId)
    {
        Db.Execute(@"INSERT INTO StockMovements(ProductId,Qty,Kind,RefType,RefId,Note,UserId) VALUES(@p,@q,@k,@rt,@ri,@n,@u)",
            "@p", productId, "@q", qty, "@k", kind, "@rt", refType, "@ri", refId, "@n", (note ?? "").Length > 300 ? note.Substring(0, 300) : (note ?? ""), "@u", userId);
    }

    // Inside the invoice transaction: an item whose description equals a tracked product's name takes stock away
    public static void OnInvoice(SqlConnection c, SqlTransaction t, int invoiceId, string invoiceNo, IList<LineItem> items)
    {
        foreach (var i in items)
        {
            object product;
            using (var cmd = Db.Command(c, t, "SELECT Id FROM Products WHERE Name=@n AND Tracked=1 AND Active=1", "@n", i.Description.Trim()))
                product = cmd.ExecuteScalar();
            if (product == null) continue;
            using (var cmd = Db.Command(c, t, @"INSERT INTO StockMovements(ProductId,Qty,Kind,RefType,RefId,Note) VALUES(@p,@q,'sale','invoice',@i,@n)",
                "@p", product, "@q", -i.Qty, "@i", invoiceId, "@n", "Invoice " + invoiceNo))
                cmd.ExecuteNonQuery();
        }
    }

    // A cancelled invoice gives its stock back (once)
    public static void RestoreInvoice(int invoiceId, int? userId)
    {
        Db.Execute(@"INSERT INTO StockMovements(ProductId,Qty,Kind,RefType,RefId,Note,UserId)
            SELECT m.ProductId, -m.Qty, 'return', 'invoice-cancel', m.RefId, 'Invoice cancelled', @u
            FROM StockMovements m WHERE m.RefType='invoice' AND m.RefId=@i AND m.Kind='sale'
            AND NOT EXISTS (SELECT 1 FROM StockMovements r WHERE r.RefType='invoice-cancel' AND r.RefId=@i AND r.ProductId=m.ProductId)",
            "@i", invoiceId, "@u", userId);
    }
}
