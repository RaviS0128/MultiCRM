using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.UI.WebControls;

public partial class ImportPage : BasePage
{
    class Field
    {
        public string Key, Label;
        public string[] Aliases;
        public Field(string key, string label, params string[] aliases) { Key = key; Label = label; Aliases = aliases; }
    }

    static Field[] Fields(string entity)
    {
        switch (entity)
        {
            case "services":
                return new[] {
                    new Field("name", "Service name (required)", "name", "service", "service name", "title"),
                    new Field("sac", "SAC", "sac", "hsn", "code"),
                    new Field("rate", "Rate", "rate", "price", "amount", "charges") };
            case "products":
                return new[] {
                    new Field("name", "Product name (required)", "name", "product", "product name", "item", "item name"),
                    new Field("sku", "SKU / code", "sku", "code", "item code", "product code"),
                    new Field("unit", "Unit", "unit", "uom"),
                    new Field("hsn", "HSN", "hsn", "hsn code"),
                    new Field("sale", "Sale price", "sale price", "price", "selling price", "rate", "mrp"),
                    new Field("cost", "Cost price", "cost price", "cost", "purchase price"),
                    new Field("reorder", "Reorder level", "reorder level", "reorder", "min stock", "minimum stock"),
                    new Field("opening", "Opening stock", "opening stock", "stock", "quantity", "qty", "in stock") };
            default:
                return new[] {
                    new Field("name", "Name (required)", "name", "full name", "fullname", "contact name", "lead name", "customer name", "sender_name", "first name"),
                    new Field("phone", "Phone", "phone", "mobile", "mobile number", "phone number", "contact number", "sender_mobile", "whatsapp"),
                    new Field("email", "Email", "email", "email id", "email address", "e-mail", "sender_email"),
                    new Field("service", "Service / product interest", "service", "product", "requirement", "subject", "query_product_name", "interest"),
                    new Field("source", "Source", "source", "lead source", "origin"),
                    new Field("stage", "Stage", "stage", "status", "lead status", "lead stage"),
                    new Field("value", "Deal value", "value", "deal value", "amount", "budget", "expected revenue"),
                    new Field("owner", "Owner (team member email or name)", "owner", "lead owner", "assigned to", "assignee", "sales rep"),
                    new Field("notes", "Notes", "notes", "note", "remarks", "comments", "description", "message", "query_message") };
        }
    }

    // The uploaded file waits in the session between the two steps
    List<List<string>> Rows
    {
        get { return Session["ImportRows"] as List<List<string>>; }
        set { Session["ImportRows"] = value; }
    }

    string Entity
    {
        get { return Session["ImportEntity"] as string ?? "leads"; }
        set { Session["ImportEntity"] = value; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("import");
        if (!Can("inventory")) { var item = ddlEntity.Items.FindByValue("products"); if (item != null) ddlEntity.Items.Remove(item); }
        if (!Can("billing")) { var item = ddlEntity.Items.FindByValue("services"); if (item != null) ddlEntity.Items.Remove(item); }
        if (IsPostBack) return;
        foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users WHERE Active=1 ORDER BY Name").Rows)
            ddlOwner.Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
    }

    static string Cell(List<string> row, int i, int max)
    {
        var s = i >= 0 && i < row.Count ? row[i] : "";
        return s.Length > max ? s.Substring(0, max) : s;
    }

    protected void ReadFile(object sender, EventArgs e)
    {
        lblMessage.Text = "";
        if (!fu.HasFile || !fu.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)) { lblMessage.Text = "Choose a CSV file."; return; }
        if (fu.PostedFile.ContentLength > 5 * 1024 * 1024) { lblMessage.Text = "The file is larger than 5 MB."; return; }
        string text;
        using (var r = new StreamReader(fu.PostedFile.InputStream, Encoding.UTF8)) text = r.ReadToEnd();
        var rows = CsvReader.Parse(text).Where(r => r.Any(c => c.Length > 0)).ToList();
        if (rows.Count < 2) { lblMessage.Text = "The file needs a heading line and at least one row."; return; }
        if (rows.Count > 5001) { lblMessage.Text = "At most 5,000 rows can be imported at a time. Split the file."; return; }
        Rows = rows;
        Entity = ddlEntity.SelectedValue;

        var headers = rows[0].Select(h => h.Trim()).ToList();
        var fields = Fields(Entity);
        rpt.DataSource = fields.Select(f => new { f.Key, f.Label }).ToList();
        rpt.DataBind();
        for (int n = 0; n < rpt.Items.Count; n++)
        {
            var ddl = (DropDownList)rpt.Items[n].FindControl("ddlColumn");
            ddl.Items.Add(new ListItem("-- skip --", "-1"));
            for (int c = 0; c < headers.Count; c++) ddl.Items.Add(new ListItem(headers[c].Length > 0 ? headers[c] : "(column " + (c + 1) + ")", c.ToString()));
            // Guess the column from its heading
            int guess = headers.FindIndex(h => fields[n].Aliases.Contains(h.ToLowerInvariant()));
            if (guess >= 0) ddl.SelectedValue = guess.ToString();
        }
        pnlLeadOptions.Visible = Entity == "leads";
        litInfo.Text = Server.HtmlEncode(rows.Count - 1 + " rows found. Check that each CRM field points to the right column of your file. Rows that already exist (same phone or email for leads, same name or SKU otherwise) are skipped.");

        var sb = new StringBuilder("<table class=\"grid\"><tr>");
        foreach (var h in headers) sb.Append("<th>" + Server.HtmlEncode(h) + "</th>");
        sb.Append("</tr>");
        foreach (var r in rows.Skip(1).Take(5))
        {
            sb.Append("<tr>");
            for (int c = 0; c < headers.Count; c++) sb.Append("<td>" + Server.HtmlEncode(Cell(r, c, 60)) + "</td>");
            sb.Append("</tr>");
        }
        sb.Append("</table>");
        litPreview.Text = sb.ToString();
        pnlUpload.Visible = false;
        pnlMap.Visible = true;
    }

    protected void Cancel(object sender, EventArgs e)
    {
        Rows = null;
        Response.Redirect("Import.aspx");
    }

    static decimal Num(string s)
    {
        decimal v;
        s = (s ?? "").Replace(",", "").Replace("Rs", "").Replace("INR", "").Replace("\u20B9", "").Trim();
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v) && v >= 0 && v <= 1000000000m ? v : 0;
    }

    protected void DoImport(object sender, EventArgs e)
    {
        var rows = Rows;
        if (rows == null) { lblMessage.Text = "The file is no longer available. Please upload it again."; pnlMap.Visible = false; pnlUpload.Visible = true; return; }
        var fields = Fields(Entity);
        var map = new Dictionary<string, int>();
        for (int n = 0; n < rpt.Items.Count; n++)
            map[fields[n].Key] = int.Parse(((DropDownList)rpt.Items[n].FindControl("ddlColumn")).SelectedValue);
        if (map["name"] < 0) { lblMessage.Text = "Match the required Name column."; return; }

        Func<List<string>, string, int, string> get = (row, key, max) => Cell(row, map[key], max).Trim();
        var users = Db.Query("SELECT Id, Name, Email FROM Users WHERE Active=1");
        int defaultOwner = int.Parse(ddlOwner.SelectedValue.Length > 0 ? ddlOwner.SelectedValue : "0");
        var defaultSource = new string((txtSource.Text.Trim().ToLowerInvariant()).Where(char.IsLetterOrDigit).ToArray());
        if (defaultSource.Length == 0) defaultSource = "import";

        int added = 0, duplicate = 0, bad = 0;
        var problems = new List<string>();
        for (int n = 1; n < rows.Count; n++)
        {
            var row = rows[n];
            var name = get(row, "name", 200);
            if (name.Length == 0) { bad++; if (problems.Count < 15) problems.Add("Row " + (n + 1) + ": no name"); continue; }
            try
            {
                string result;
                if (Entity == "services") result = ImportService(row, name, get, map);
                else if (Entity == "products") result = ImportProduct(row, name, get);
                else result = ImportLead(row, name, get, users, defaultOwner, defaultSource);
                if (result == "ok") added++;
                else if (result == "duplicate") duplicate++;
                else { bad++; if (problems.Count < 15) problems.Add("Row " + (n + 1) + ": " + result); }
            }
            catch (Exception ex)
            {
                bad++;
                if (problems.Count < 15) problems.Add("Row " + (n + 1) + ": " + ex.Message);
            }
        }
        Rows = null;
        Audit.Log(this, "import", Entity, null, "CSV import (" + Entity + "): " + added + " added, " + duplicate + " duplicates, " + bad + " not imported");
        var sb = new StringBuilder("<p>Added: <b>" + added + "</b>. Already existed (skipped): <b>" + duplicate + "</b>. Not imported: <b>" + bad + "</b>.</p>");
        if (problems.Count > 0)
        {
            sb.Append("<ul>");
            foreach (var p in problems) sb.Append("<li>" + Server.HtmlEncode(p) + "</li>");
            sb.Append("</ul>");
        }
        litResult.Text = sb.ToString();
        pnlMap.Visible = false;
        pnlDone.Visible = true;
    }

    string ImportLead(List<string> row, string name, Func<List<string>, string, int, string> get, DataTable users, int defaultOwner, string defaultSource)
    {
        var phone = get(row, "phone", 50);
        var email = get(row, "email", 200);
        if (Duplicates.Find(phone, email, 0).Rows.Count > 0) return "duplicate";

        var owner = defaultOwner;
        var who = get(row, "owner", 200).ToLowerInvariant();
        if (who.Length > 0)
            foreach (DataRow u in users.Rows)
                if (((string)u["Email"]).ToLowerInvariant() == who || ((string)u["Name"]).ToLowerInvariant() == who) owner = (int)u["Id"];

        var stage = LeadService.Stages.FirstOrDefault(s => s.Equals(get(row, "stage", 30), StringComparison.OrdinalIgnoreCase)) ?? "New";
        var source = new string(get(row, "source", 40).ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (source.Length == 0) source = defaultSource;
        if (source.Length > 20) source = source.Substring(0, 20);

        var id = Convert.ToInt32(Db.Scalar(@"INSERT INTO Leads(Name,Phone,Email,Service,Source,Stage,Value,OwnerId,WonAt)
            VALUES(@n,@p,@e,@s,@src,@st,@v,@o,CASE WHEN @st='Won' THEN SYSUTCDATETIME() END); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            "@n", name, "@p", phone, "@e", email, "@s", get(row, "service", 200), "@src", source, "@st", stage,
            "@v", Num(get(row, "value", 30)), "@o", owner > 0 ? (object)owner : null));
        var notes = get(row, "notes", 2000);
        if (notes.Length > 0) Db.Execute("INSERT INTO Notes(LeadId,UserId,Body) VALUES(@l,@u,@b)", "@l", id, "@u", UserId, "@b", notes);
        return "ok";
    }

    string ImportService(List<string> row, string name, Func<List<string>, string, int, string> get, Dictionary<string, int> map)
    {
        if (Db.Row("SELECT Id FROM Services WHERE Name=@n", "@n", name) != null) return "duplicate";
        Db.Execute("INSERT INTO Services(Name,Sac,Rate) VALUES(@n,@s,@r)", "@n", name, "@s", get(row, "sac", 20), "@r", Num(get(row, "rate", 30)));
        return "ok";
    }

    string ImportProduct(List<string> row, string name, Func<List<string>, string, int, string> get)
    {
        var sku = get(row, "sku", 40);
        if (Db.Row("SELECT Id FROM Products WHERE Name=@n OR (@s<>'' AND Sku=@s)", "@n", name, "@s", sku) != null) return "duplicate";
        var opening = Num(get(row, "opening", 30));
        return Inventory.CreateProduct(sku, name, get(row, "unit", 20), get(row, "hsn", 20), Num(get(row, "sale", 30)),
            Num(get(row, "cost", 30)), Num(get(row, "reorder", 30)), opening, UserId) ?? "ok";
    }
}
