using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

// Item rows shared by quotations and invoices
public partial class ItemRows : UserControl
{
    const int Rows = 8;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind(new List<LineItem>());
    }

    public void Bind(IList<LineItem> items)
    {
        var services = Db.Query("SELECT Id,Name,Sac,Rate FROM Services WHERE Active=1 ORDER BY Name");
        var map = new Dictionary<string, object>();
        foreach (DataRow s in services.Rows)
            map[s["Id"].ToString()] = new Dictionary<string, object> {
                { "name", s["Name"] }, { "sac", s["Sac"] },
                { "rate", ((decimal)s["Rate"]).ToString("0.##", CultureInfo.InvariantCulture) } };
        // Products with stock tracking can be picked too (key p<id>); the invoice then reduces their stock
        DataTable products = ((BasePage)Page).Can("inventory")
            ? Db.Query("SELECT p.Id, p.Name, p.Hsn, p.SalePrice, " + Inventory.StockSql + " AS Stock FROM Products p WHERE p.Active=1 ORDER BY p.Name")
            : new DataTable();
        foreach (DataRow s in products.Rows)
            map["p" + s["Id"]] = new Dictionary<string, object> {
                { "name", s["Name"] }, { "sac", s["Hsn"] },
                { "rate", ((decimal)s["SalePrice"]).ToString("0.##", CultureInfo.InvariantCulture) } };
        hfServices.Value = new JavaScriptSerializer().Serialize(map);

        rpt.DataSource = Enumerable.Range(0, Math.Max(Rows, items.Count)).ToArray();
        rpt.DataBind();
        for (int i = 0; i < rpt.Items.Count; i++)
        {
            var row = rpt.Items[i];
            var ddl = (DropDownList)row.FindControl("ddlService");
            ddl.Items.Add(new ListItem("-- select service --", ""));
            foreach (DataRow s in services.Rows) ddl.Items.Add(new ListItem((string)s["Name"], s["Id"].ToString()));
            foreach (DataRow s in products.Rows)
                ddl.Items.Add(new ListItem("Product: " + (string)s["Name"] + " (" + ((decimal)s["Stock"]).ToString("0.##", CultureInfo.InvariantCulture) + " in stock)", "p" + s["Id"]));
            if (i >= items.Count) continue;
            Box(row, "txtDesc").Text = items[i].Description;
            Box(row, "txtSac").Text = items[i].Sac;
            Box(row, "txtQty").Text = items[i].Qty.ToString("0.##", CultureInfo.InvariantCulture);
            Box(row, "txtRate").Text = items[i].Rate.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }

    static TextBox Box(RepeaterItem row, string id) { return (TextBox)row.FindControl(id); }

    // null if invalid
    public List<LineItem> Read()
    {
        var list = new List<LineItem>();
        foreach (RepeaterItem row in rpt.Items)
        {
            var desc = Box(row, "txtDesc").Text.Trim();
            if (desc.Length == 0) continue;
            decimal qty, rate;
            if (!BasePage.TryNumber(Box(row, "txtQty").Text, out qty) || !BasePage.TryNumber(Box(row, "txtRate").Text, out rate)
                || qty <= 0 || qty > 100000m || rate > 100000000m)
                return null;
            list.Add(new LineItem { Description = desc, Sac = Box(row, "txtSac").Text.Trim(), Qty = qty, Rate = rate, Amount = Math.Round(qty * rate, 2) });
        }
        return list.Count == 0 ? null : list;
    }
}
