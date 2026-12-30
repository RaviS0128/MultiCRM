using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;

public partial class ReportBuilderPage : BasePage
{
    List<ReportSet> sets;
    ReportSet Current { get { return sets.FirstOrDefault(s => s.Key == ddlSet.SelectedValue); } }

    protected void Page_Load(object sender, EventArgs e)
    {
        sets = ReportSets.All().Where(s => Can(s.Permission)).ToList();
        if (sets.Count == 0) throw new System.Web.HttpException(403, "You do not have permission for this page");
        if (IsPostBack) return;
        foreach (var s in sets) ddlSet.Items.Add(new ListItem(s.Label, s.Key));
        BuildSet(null);
        BindSaved();
    }

    // Builds the column / filter controls for the chosen data set
    void BuildSet(Dictionary<string, object> config)
    {
        var set = Current;
        cblFields.Items.Clear();
        foreach (var f in set.Fields) cblFields.Items.Add(new ListItem(f.Label, f.Key) { Selected = true });
        ddlGroup.Items.Clear();
        ddlGroup.Items.Add(new ListItem("No grouping", ""));
        foreach (var g in set.Groups) ddlGroup.Items.Add(new ListItem(g.Label, g.Key));
        litDate.Text = set.DateExpr == null ? "" : Server.HtmlEncode(set.DateLabel) + " ";
        txtFrom.Visible = txtTo.Visible = set.DateExpr != null;
        txtFrom.Text = txtTo.Text = "";
        var dropdowns = new[] { ddlF1, ddlF2, ddlF3 };
        var labels = new[] { litF1, litF2, litF3 };
        for (int i = 0; i < 3; i++)
        {
            dropdowns[i].Items.Clear();
            dropdowns[i].Visible = i < set.Filters.Count;
            labels[i].Text = i < set.Filters.Count ? " " + Server.HtmlEncode(set.Filters[i].Label) + " " : "";
            if (i >= set.Filters.Count) continue;
            var f = set.Filters[i];
            dropdowns[i].Items.Add(new ListItem("Any", ""));
            if (f.Options == null)
                foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users ORDER BY Name").Rows)
                    dropdowns[i].Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
            else foreach (var o in f.Options) dropdowns[i].Items.Add(new ListItem(o, o));
        }
        if (config == null) return;
        var keys = new HashSet<string>(Strings(config, "fields"));
        foreach (ListItem i in cblFields.Items) i.Selected = keys.Contains(i.Value);
        Pick(ddlGroup, Text(config, "group"));
        txtFrom.Text = Text(config, "from");
        txtTo.Text = Text(config, "to");
        Pick(ddlF1, Text(config, "f1")); Pick(ddlF2, Text(config, "f2")); Pick(ddlF3, Text(config, "f3"));
    }

    static void Pick(DropDownList d, string value)
    {
        var item = d.Items.FindByValue(value ?? "");
        if (item != null) d.SelectedValue = item.Value;
    }

    static string Text(Dictionary<string, object> d, string key)
    {
        object v;
        return d.TryGetValue(key, out v) && v != null ? Convert.ToString(v) : "";
    }

    static IEnumerable<string> Strings(Dictionary<string, object> d, string key)
    {
        object v;
        var items = d.TryGetValue(key, out v) ? v as System.Collections.IEnumerable : null;
        if (items == null || v is string) yield break;
        foreach (var x in items) yield return Convert.ToString(x);
    }

    protected void ChangeSet(object sender, EventArgs e) { BuildSet(null); gv.DataSource = null; gv.DataBind(); litCount.Text = ""; }

    // Builds the SQL from the fixed definitions; user input only becomes parameters
    DataTable Query(int top, out string error)
    {
        error = "";
        var set = Current;
        var args = new List<object> { "@a", SeeAll, "@u", UserId };
        var where = new StringBuilder(set.Scope);
        if (set.DateExpr != null)
        {
            DateTime from, to;
            if (txtFrom.Text.Length > 0)
            {
                if (!TryDate(txtFrom.Text, out from)) { error = "Check the dates."; return null; }
                where.Append(" AND " + set.DateExpr + ">=@f"); args.Add("@f"); args.Add(from);
            }
            if (txtTo.Text.Length > 0)
            {
                if (!TryDate(txtTo.Text, out to)) { error = "Check the dates."; return null; }
                where.Append(" AND " + set.DateExpr + "<DATEADD(DAY,1,@t)"); args.Add("@t"); args.Add(to);
            }
        }
        var dropdowns = new[] { ddlF1, ddlF2, ddlF3 };
        for (int i = 0; i < set.Filters.Count && i < 3; i++)
        {
            var value = dropdowns[i].SelectedValue;
            if (value.Length == 0) continue;
            var f = set.Filters[i];
            where.Append(" AND " + f.Expr + "=@v" + i);
            args.Add("@v" + i);
            if (f.Options == null) { int id; if (!int.TryParse(value, out id)) { error = "Check the filters."; return null; } args.Add(id); }
            else args.Add(value);
        }

        string sql;
        var group = set.Groups.FirstOrDefault(g => g.Key == ddlGroup.SelectedValue);
        if (group != null)
        {
            var agg = set.SumExpr != null ? ", SUM(" + set.SumExpr + ") AS [Total " + set.SumLabel + "], AVG(" + set.SumExpr + ") AS [Average " + set.SumLabel + "]" : "";
            sql = "SELECT " + group.Expr + " AS [" + group.Label + "], COUNT(*) AS [Rows]" + agg + " FROM " + set.From + " WHERE " + where
                + " GROUP BY " + group.Expr + " ORDER BY 2 DESC";
        }
        else
        {
            var picked = set.Fields.Where(f => cblFields.Items.FindByValue(f.Key) != null && cblFields.Items.FindByValue(f.Key).Selected).ToList();
            if (picked.Count == 0) { error = "Choose at least one column."; return null; }
            sql = "SELECT TOP " + top + " " + string.Join(", ", picked.Select(f => f.Expr + " AS [" + f.Label + "]"))
                + " FROM " + set.From + " WHERE " + where + " ORDER BY " + set.OrderBy;
        }
        return Db.Query(sql, args.ToArray());
    }

    protected void Run(object sender, EventArgs e)
    {
        string error;
        var t = Query(2000, out error);
        lblError.Text = error;
        if (t == null) return;
        gv.DataSource = t;
        gv.DataBind();
        litCount.Text = "<p class=\"mute\">" + t.Rows.Count + " rows" + (t.Rows.Count == 2000 && ddlGroup.SelectedValue.Length == 0 ? " (first 2,000 shown; the CSV has more)" : "") + "</p>";
    }

    static string Csv(object value)
    {
        var s = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    protected void Export(object sender, EventArgs e)
    {
        string error;
        var t = Query(20000, out error);
        lblError.Text = error;
        if (t == null) return;
        Audit.Log(this, "export", "report", null, "Custom report exported: " + Current.Label);
        var sb = new StringBuilder(string.Join(",", t.Columns.Cast<DataColumn>().Select(c => Csv(c.ColumnName))) + "\r\n");
        foreach (DataRow r in t.Rows) sb.Append(string.Join(",", r.ItemArray.Select(Csv)) + "\r\n");
        Response.Clear();
        Response.ContentType = "text/csv";
        Response.AddHeader("Content-Disposition", "attachment; filename=report.csv");
        Response.BinaryWrite(Encoding.UTF8.GetPreamble());
        Response.Write(sb.ToString());
        Response.End();
    }

    void BindSaved()
    {
        ddlSaved.Items.Clear();
        foreach (DataRow r in Db.Query("SELECT Id, Name FROM SavedReports ORDER BY Name").Rows)
            ddlSaved.Items.Add(new ListItem((string)r["Name"], r["Id"].ToString()));
        btnLoad.Visible = btnDelete.Visible = ddlSaved.Items.Count > 0;
        ddlSaved.Visible = ddlSaved.Items.Count > 0;
    }

    protected void SaveReport(object sender, EventArgs e)
    {
        var name = txtName.Text.Trim();
        if (name.Length == 0) { lblSaved.Text = "Enter a name."; return; }
        var config = new Dictionary<string, object> {
            { "ds", ddlSet.SelectedValue },
            { "fields", cblFields.Items.Cast<ListItem>().Where(i => i.Selected).Select(i => i.Value).ToArray() },
            { "group", ddlGroup.SelectedValue }, { "from", txtFrom.Text }, { "to", txtTo.Text },
            { "f1", ddlF1.SelectedValue }, { "f2", ddlF2.SelectedValue }, { "f3", ddlF3.SelectedValue } };
        Db.Execute("INSERT INTO SavedReports(Name,Config,UserId) VALUES(@n,@c,@u)", "@n", name, "@c", new JavaScriptSerializer().Serialize(config), "@u", UserId);
        txtName.Text = "";
        lblSaved.Text = "Saved.";
        BindSaved();
    }

    protected void LoadSaved(object sender, EventArgs e)
    {
        int id;
        if (!int.TryParse(ddlSaved.SelectedValue, out id)) return;
        var row = Db.Row("SELECT Config FROM SavedReports WHERE Id=@i", "@i", id);
        if (row == null) return;
        var config = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>((string)row["Config"]);
        Pick(ddlSet, Text(config, "ds"));
        BuildSet(config);
        Run(sender, e);
    }

    protected void DeleteSaved(object sender, EventArgs e)
    {
        int id;
        if (int.TryParse(ddlSaved.SelectedValue, out id)) Db.Execute("DELETE FROM SavedReports WHERE Id=@i", "@i", id);
        BindSaved();
    }
}
