using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

public partial class PayrollPage : BasePage
{
    bool Admin { get { return Can("payroll"); } }

    protected void Page_Load(object sender, EventArgs e)
    {
        pnlStructure.Visible = Admin;
        btnGenerate.Visible = btnPaidAll.Visible = Admin;
        if (!Admin) litNote.Text = "Your payslips.";
        else litNote.Text = "Calculate uses the salary structure and the Attendance of the month: unpaid days reduce the earnings in proportion to the days in the month; PF is a percentage of the (reduced) basic; professional tax and other deductions are fixed. Paid payslips are never changed.";
        if (IsPostBack) return;
        txtMonth.Text = Today().ToString("yyyy-MM", CultureInfo.InvariantCulture);
        if (Admin)
        {
            foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users WHERE Active=1 ORDER BY Name").Rows)
                ddlUser.Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
            LoadStructure();
        }
        Bind();
    }

    bool Month(out DateTime month) { return TryDate(txtMonth.Text + "-01", out month); }

    string N(object v) { return ((decimal)v).ToString("0.##", CultureInfo.InvariantCulture); }

    void LoadStructure()
    {
        int id;
        if (!int.TryParse(ddlUser.SelectedValue, out id)) return;
        var p = Db.Row("SELECT * FROM EmployeeProfiles WHERE UserId=@u", "@u", id);
        txtDesignation.Text = p == null ? "" : (string)p["Designation"];
        txtJoin.Text = p == null || p["JoinDate"] == DBNull.Value ? "" : ((DateTime)p["JoinDate"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        txtBasic.Text = p == null ? "0" : N(p["Basic"]);
        txtHra.Text = p == null ? "0" : N(p["Hra"]);
        txtOther.Text = p == null ? "0" : N(p["OtherAllowance"]);
        txtPf.Text = p == null ? "0" : N(p["PfPercent"]);
        txtPt.Text = p == null ? "0" : N(p["ProfTax"]);
        txtOd.Text = p == null ? "0" : N(p["OtherDeduction"]);
        txtBank.Text = p == null ? "" : (string)p["BankAccount"];
    }

    protected void PickUser(object sender, EventArgs e) { LoadStructure(); lblMessage.Text = ""; }

    protected void SaveStructure(object sender, EventArgs e)
    {
        RequirePermission("payroll");
        int id;
        decimal basic, hra, other, pf, pt, od;
        DateTime join = DateTime.MinValue;
        if (!int.TryParse(ddlUser.SelectedValue, out id) || !TryNumber(txtBasic.Text, out basic) || !TryNumber(txtHra.Text, out hra)
            || !TryNumber(txtOther.Text, out other) || !TryNumber(txtPf.Text, out pf) || pf > 100 || !TryNumber(txtPt.Text, out pt) || !TryNumber(txtOd.Text, out od)
            || (txtJoin.Text.Length > 0 && !TryDate(txtJoin.Text, out join)))
        {
            lblMessage.Text = "Check the amounts (numbers, PF at most 100) and the date.";
            return;
        }
        Db.Execute(@"UPDATE EmployeeProfiles SET Designation=@d, JoinDate=@j, Basic=@b, Hra=@h, OtherAllowance=@o, PfPercent=@pf, ProfTax=@pt, OtherDeduction=@od, BankAccount=@bk WHERE UserId=@u;
            IF @@ROWCOUNT=0 INSERT INTO EmployeeProfiles(UserId,Designation,JoinDate,Basic,Hra,OtherAllowance,PfPercent,ProfTax,OtherDeduction,BankAccount)
            VALUES(@u,@d,@j,@b,@h,@o,@pf,@pt,@od,@bk)",
            "@u", id, "@d", txtDesignation.Text.Trim(), "@j", txtJoin.Text.Length > 0 ? (object)join : null, "@b", basic, "@h", hra, "@o", other,
            "@pf", pf, "@pt", pt, "@od", od, "@bk", txtBank.Text.Trim());
        Audit.Log(this, "salary", "user", id, "Salary structure saved");
        lblMessage.Text = "Saved.";
    }

    void Bind()
    {
        DateTime month;
        if (!Month(out month)) { lblMessage.Text = "Choose a month."; return; }
        var t = Db.Query(@"SELECT r.Id, u.Name, r.AbsentDays, r.Gross, r.Pf+r.ProfTax+r.OtherDeduction AS Deductions, r.Net, r.Status
            FROM Payroll r JOIN Users u ON u.Id=r.UserId WHERE r.MonthStart=@m AND (@a=1 OR r.UserId=@u) ORDER BY u.Name",
            "@m", month, "@a", Admin, "@u", UserId);
        gv.DataSource = t;
        gv.DataBind();
        litTotal.Text = Admin && t.Rows.Count > 0 ? "Total net pay: Rs " + t.AsEnumerable().Sum(r => (decimal)r["Net"]).ToString("N2", CultureInfo.InvariantCulture) : "";
    }

    protected void Show(object sender, EventArgs e) { Bind(); }

    protected void Generate(object sender, EventArgs e)
    {
        RequirePermission("payroll");
        DateTime month;
        if (!Month(out month)) return;
        int count = PayrollService.Generate(month);
        Audit.Log(this, "payroll", "month", null, "Payroll calculated for " + month.ToString("yyyy-MM", CultureInfo.InvariantCulture) + " (" + count + " employees)");
        lblMessage.Text = count == 0 ? "No employee has a salary structure yet. Add one above." : "Payroll calculated for " + count + " employees.";
        Bind();
    }

    protected void PaidAll(object sender, EventArgs e)
    {
        RequirePermission("payroll");
        DateTime month;
        if (!Month(out month)) return;
        Db.Execute("UPDATE Payroll SET Status='Paid', PaidOn=@d WHERE MonthStart=@m AND Status='Draft'", "@d", Today(), "@m", month);
        Audit.Log(this, "payroll", "month", null, "Payroll marked paid for " + month.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        Bind();
    }

    protected void RowCommand(object sender, GridViewCommandEventArgs e)
    {
        int index;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out index)) return;
        var id = (int)gv.DataKeys[index].Value;
        // Members see only their own payslips
        var row = Db.Row("SELECT r.Id, r.UserId, r.MonthStart, u.Name FROM Payroll r JOIN Users u ON u.Id=r.UserId WHERE r.Id=@i", "@i", id);
        if (row == null || (!Admin && (int)row["UserId"] != UserId)) return;
        if (e.CommandName == "paid")
        {
            RequirePermission("payroll");
            Db.Execute("UPDATE Payroll SET Status='Paid', PaidOn=@d WHERE Id=@i AND Status='Draft'", "@d", Today(), "@i", id);
            Bind();
        }
        else if (e.CommandName == "pdf")
        {
            var bytes = PdfDocs.Payslip(id);
            var file = "Payslip-" + new string(((string)row["Name"]).Where(char.IsLetterOrDigit).ToArray()) + "-" + ((DateTime)row["MonthStart"]).ToString("yyyy-MM", CultureInfo.InvariantCulture) + ".pdf";
            Response.Clear();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + file);
            Response.BinaryWrite(bytes);
            Response.End();
        }
    }
}
