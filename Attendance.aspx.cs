using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web.UI.WebControls;

public partial class AttendancePage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        RequirePermission("payroll");
        if (IsPostBack) return;
        foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users WHERE Active=1 ORDER BY Name").Rows)
            ddlUser.Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
        txtMonth.Text = Today().ToString("yyyy-MM", CultureInfo.InvariantCulture);
        txtDay.Text = Today().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Summary();
    }

    bool Month(out DateTime month)
    {
        return TryDate(txtMonth.Text + "-01", out month);
    }

    protected void Show(object sender, EventArgs e)
    {
        DateTime month;
        if (!Month(out month) || ddlUser.SelectedValue.Length == 0) { lblMessage.Text = "Choose an employee and a month."; return; }
        lblMessage.Text = "";
        hfUser.Value = ddlUser.SelectedValue;
        hfMonth.Value = month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var saved = new Dictionary<DateTime, DataRow>();
        foreach (DataRow r in Db.Query("SELECT WorkDate, Status, Note FROM Attendance WHERE UserId=@u AND WorkDate>=@f AND WorkDate<@t",
            "@u", int.Parse(hfUser.Value), "@f", month, "@t", month.AddMonths(1)).Rows)
            saved[(DateTime)r["WorkDate"]] = r;
        var days = new List<object>();
        for (var d = month; d < month.AddMonths(1); d = d.AddDays(1))
            days.Add(new { Date = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Day = d.DayOfWeek.ToString(),
                Note = saved.ContainsKey(d) ? (string)saved[d]["Note"] : "" });
        rpt.DataSource = days;
        rpt.DataBind();
        for (int i = 0; i < rpt.Items.Count; i++)
        {
            var date = DateTime.ParseExact(((HiddenField)rpt.Items[i].FindControl("hfDate")).Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (saved.ContainsKey(date)) ((DropDownList)rpt.Items[i].FindControl("ddlStatus")).SelectedValue = (string)saved[date]["Status"];
        }
        pnlDays.Visible = true;
    }

    protected void Save(object sender, EventArgs e)
    {
        int userId;
        if (!int.TryParse(hfUser.Value, out userId)) return;
        int changes = 0;
        foreach (RepeaterItem item in rpt.Items)
        {
            DateTime date;
            if (!TryDate(((HiddenField)item.FindControl("hfDate")).Value, out date)) continue;
            var status = ((DropDownList)item.FindControl("ddlStatus")).SelectedValue;
            var note = ((TextBox)item.FindControl("txtNote")).Text.Trim();
            if (status.Length == 0) Db.Execute("DELETE FROM Attendance WHERE UserId=@u AND WorkDate=@d", "@u", userId, "@d", date);
            else Db.Execute(@"UPDATE Attendance SET Status=@s, Note=@n WHERE UserId=@u AND WorkDate=@d;
                IF @@ROWCOUNT=0 INSERT INTO Attendance(UserId,WorkDate,Status,Note) VALUES(@u,@d,@s,@n)", "@u", userId, "@d", date, "@s", status, "@n", note);
            changes++;
        }
        Audit.Log(this, "attendance", "user", userId, "Attendance saved for " + hfMonth.Value.Substring(0, 7));
        lblMessage.Text = "Saved.";
        Summary();
    }

    protected void MarkAll(object sender, EventArgs e)
    {
        DateTime day;
        if (!TryDate(txtDay.Text, out day)) { lblMessage.Text = "Choose a date."; return; }
        Db.Execute(@"INSERT INTO Attendance(UserId,WorkDate,Status) SELECT u.Id,@d,'P' FROM Users u WHERE u.Active=1
            AND NOT EXISTS (SELECT 1 FROM Attendance a WHERE a.UserId=u.Id AND a.WorkDate=@d)", "@d", day);
        lblMessage.Text = "Marked present for everyone who had no entry on " + day.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) + ".";
        Summary();
    }

    void Summary()
    {
        DateTime month;
        if (!Month(out month)) return;
        var t = Db.Query(@"SELECT u.Name,
            SUM(CASE WHEN a.Status='P' THEN 1 ELSE 0 END) AS P, SUM(CASE WHEN a.Status='A' THEN 1 ELSE 0 END) AS A,
            SUM(CASE WHEN a.Status='H' THEN 1 ELSE 0 END) AS H, SUM(CASE WHEN a.Status='L' THEN 1 ELSE 0 END) AS L
            FROM Users u LEFT JOIN Attendance a ON a.UserId=u.Id AND a.WorkDate>=@f AND a.WorkDate<@t
            WHERE u.Active=1 GROUP BY u.Name ORDER BY u.Name", "@f", month, "@t", month.AddMonths(1));
        var sb = new StringBuilder("<table class=\"grid\"><tr><th>Employee</th><th>Present</th><th>Absent</th><th>Half day</th><th>Paid leave</th></tr>");
        foreach (DataRow r in t.Rows)
            sb.Append("<tr><td>" + Server.HtmlEncode((string)r["Name"]) + "</td><td>" + r["P"] + "</td><td>" + r["A"] + "</td><td>" + r["H"] + "</td><td>" + r["L"] + "</td></tr>");
        sb.Append("</table>");
        litSummary.Text = sb.ToString();
    }
}
