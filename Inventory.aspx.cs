using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

public partial class InventoryPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("inventory");
        if (IsPostBack) return;
        Bind();
    }

    void Bind()
    {
        var t = Db.Query(@"SELECT p.Id, p.Sku, p.Name, p.Unit, p.Hsn, p.SalePrice, p.CostPrice, p.ReorderLevel, p.Tracked, p.Active,
            " + Inventory.StockSql + @" AS Stock,
            CASE WHEN p.Active=0 THEN 'Inactive' WHEN p.Tracked=0 THEN 'Not tracked' WHEN " + Inventory.StockSql + @"<=0 THEN 'Out of stock'
                 WHEN " + Inventory.StockSql + @"<=p.ReorderLevel THEN 'Low stock' ELSE 'OK' END AS State
            FROM Products p ORDER BY p.Active DESC, p.Name");
        var tracked = t.AsEnumerable().Where(r => (bool)r["Active"] && (bool)r["Tracked"]).ToList();
        litCount.Text = t.Rows.Count.ToString();
        litLow.Text = tracked.Count(r => (decimal)r["Stock"] <= (decimal)r["ReorderLevel"]).ToString();
        litValue.Text = "Rs " + tracked.Sum(r => Math.Max(0, (decimal)r["Stock"]) * (decimal)r["CostPrice"]).ToString("N0", CultureInfo.InvariantCulture);
        if (chkLowOnly.Checked)
        {
            var low = t.AsEnumerable().Where(r => (string)r["State"] == "Low stock" || (string)r["State"] == "Out of stock").ToList();
            var filtered = t.Clone();
            foreach (var r in low) filtered.ImportRow(r);
            t = filtered;
        }
        gv.DataSource = t;
        gv.DataBind();
        ddlProduct.Items.Clear();
        foreach (DataRow r in Db.Query("SELECT Id, Name FROM Products WHERE Active=1 ORDER BY Name").Rows)
            ddlProduct.Items.Add(new ListItem((string)r["Name"], r["Id"].ToString()));
    }

    protected void Filter(object sender, EventArgs e) { Bind(); }

    bool Number(string text, out decimal value)
    {
        return TryNumber(string.IsNullOrWhiteSpace(text) ? "0" : text, out value);
    }

    protected void SaveProduct(object sender, EventArgs e)
    {
        decimal sale, cost, reorder, opening;
        if (!Number(txtSale.Text, out sale) || !Number(txtCost.Text, out cost) || !Number(txtReorder.Text, out reorder))
        {
            lblMessage.Text = "Prices and reorder level must be numbers.";
            return;
        }
        int edit = int.Parse(hfEdit.Value);
        if (edit == 0)
        {
            if (!decimal.TryParse(string.IsNullOrWhiteSpace(txtOpening.Text) ? "0" : txtOpening.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out opening))
            {
                lblMessage.Text = "Opening stock must be a number.";
                return;
            }
            var error = Inventory.CreateProduct(txtSku.Text, txtName.Text, txtUnit.Text, txtHsn.Text, sale, cost, reorder, opening, UserId);
            if (error != null) { lblMessage.Text = error; return; }
            if (!chkTracked.Checked)
                Db.Execute("UPDATE Products SET Tracked=0 WHERE Name=@n", "@n", txtName.Text.Trim());
            Audit.Log(this, "create", "product", null, "Product added: " + txtName.Text.Trim());
        }
        else
        {
            var name = txtName.Text.Trim();
            var sku = txtSku.Text.Trim();
            if (name.Length == 0) { lblMessage.Text = "Enter the product name."; return; }
            if (Db.Row("SELECT Id FROM Products WHERE Id<>@i AND (Name=@n OR (@s<>'' AND Sku=@s))", "@i", edit, "@n", name, "@s", sku) != null)
            { lblMessage.Text = "Another product has this name or SKU."; return; }
            Db.Execute(@"UPDATE Products SET Name=@n, Sku=@s, Unit=@u, Hsn=@h, SalePrice=@sp, CostPrice=@cp, ReorderLevel=@r, Tracked=@t WHERE Id=@i",
                "@n", name, "@s", sku, "@u", string.IsNullOrWhiteSpace(txtUnit.Text) ? "pcs" : txtUnit.Text.Trim(), "@h", txtHsn.Text.Trim(),
                "@sp", sale, "@cp", cost, "@r", reorder, "@t", chkTracked.Checked, "@i", edit);
            Audit.Log(this, "update", "product", edit, "Product updated: " + name);
        }
        ClearForm();
        lblMessage.Text = "Saved.";
        Bind();
    }

    void ClearForm()
    {
        hfEdit.Value = "0";
        txtName.Text = txtSku.Text = txtHsn.Text = txtSale.Text = txtCost.Text = "";
        txtUnit.Text = "pcs"; txtReorder.Text = "0"; txtOpening.Text = "0";
        chkTracked.Checked = true;
        litFormTitle.Text = "Add product";
        txtOpening.Visible = litOpeningLabel.Visible = true;
        btnCancelEdit.Visible = false;
    }

    protected void CancelEdit(object sender, EventArgs e) { ClearForm(); lblMessage.Text = ""; }

    protected void RowCommand(object sender, GridViewCommandEventArgs e)
    {
        int index;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out index)) return;
        var id = (int)gv.DataKeys[index].Value;
        if (e.CommandName == "toggle")
        {
            Db.Execute("UPDATE Products SET Active = 1 - Active WHERE Id=@i", "@i", id);
            Bind();
        }
        else if (e.CommandName == "edit")
        {
            var p = Db.Row("SELECT * FROM Products WHERE Id=@i", "@i", id);
            if (p == null) return;
            hfEdit.Value = id.ToString();
            txtName.Text = (string)p["Name"]; txtSku.Text = (string)p["Sku"]; txtUnit.Text = (string)p["Unit"]; txtHsn.Text = (string)p["Hsn"];
            txtSale.Text = ((decimal)p["SalePrice"]).ToString("0.##", CultureInfo.InvariantCulture);
            txtCost.Text = ((decimal)p["CostPrice"]).ToString("0.##", CultureInfo.InvariantCulture);
            txtReorder.Text = ((decimal)p["ReorderLevel"]).ToString("0.##", CultureInfo.InvariantCulture);
            chkTracked.Checked = (bool)p["Tracked"];
            litFormTitle.Text = "Edit product";
            txtOpening.Visible = litOpeningLabel.Visible = false;
            btnCancelEdit.Visible = true;
        }
        else if (e.CommandName == "history")
        {
            var p = Db.Row("SELECT Name FROM Products WHERE Id=@i", "@i", id);
            if (p == null) return;
            litHistoryTitle.Text = "Stock history: " + Server.HtmlEncode((string)p["Name"]);
            gvHistory.DataSource = Db.Query(@"SELECT TOP 100 CONVERT(CHAR(16), m.CreatedAt, 120) AS Created, m.Kind, m.Qty, m.Note, ISNULL(u.Name,'') AS UserName
                FROM StockMovements m LEFT JOIN Users u ON u.Id=m.UserId WHERE m.ProductId=@i ORDER BY m.Id DESC", "@i", id);
            gvHistory.DataBind();
            pnlHistory.Visible = true;
        }
    }

    protected void AddMovement(object sender, EventArgs e)
    {
        int product;
        decimal qty;
        if (!int.TryParse(ddlProduct.SelectedValue, out product) || !TryNumber(txtQty.Text, out qty) || qty <= 0)
        {
            lblMessage.Text = "Choose a product and enter a quantity above zero.";
            return;
        }
        var kind = ddlKind.SelectedValue;
        var signed = kind == "adjust-" ? -qty : qty;
        Inventory.Move(product, signed, kind.StartsWith("adjust") ? "adjust" : kind, null, null, txtNote.Text.Trim(), UserId);
        Audit.Log(this, "stock", "product", product, kind + " " + signed.ToString("0.##", CultureInfo.InvariantCulture));
        txtQty.Text = txtNote.Text = "";
        lblMessage.Text = "Stock updated.";
        Bind();
    }
}
