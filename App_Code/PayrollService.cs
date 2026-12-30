using System;
using System.Data;

// Monthly salary calculation. Unmarked days count as present; an absent day is unpaid, a half day is half unpaid.
public static class PayrollService
{
    // Creates or refreshes the Draft payslips of a month; paid ones are never changed. Returns how many were written.
    public static int Generate(DateTime monthStart)
    {
        monthStart = new DateTime(monthStart.Year, monthStart.Month, 1);
        var days = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        int written = 0;
        foreach (DataRow p in Db.Query(@"SELECT u.Id, e.Basic, e.Hra, e.OtherAllowance, e.PfPercent, e.ProfTax, e.OtherDeduction, e.JoinDate
            FROM Users u JOIN EmployeeProfiles e ON e.UserId=u.Id WHERE u.Active=1 AND (e.Basic+e.Hra+e.OtherAllowance)>0").Rows)
        {
            var userId = (int)p["Id"];
            if (Db.Row("SELECT Id FROM Payroll WHERE UserId=@u AND MonthStart=@m AND Status='Paid'", "@u", userId, "@m", monthStart) != null) continue;

            var absent = Convert.ToDecimal(Db.Scalar(@"SELECT ISNULL(SUM(CASE WHEN Status='A' THEN 1.0 WHEN Status='H' THEN 0.5 ELSE 0 END),0)
                FROM Attendance WHERE UserId=@u AND WorkDate>=@f AND WorkDate<=@t", "@u", userId, "@f", monthStart, "@t", monthEnd));
            // Joined during the month: the days before joining are unpaid
            if (p["JoinDate"] != DBNull.Value && (DateTime)p["JoinDate"] > monthStart && (DateTime)p["JoinDate"] <= monthEnd)
                absent += ((DateTime)p["JoinDate"] - monthStart).Days;
            if (p["JoinDate"] != DBNull.Value && (DateTime)p["JoinDate"] > monthEnd) absent = days;
            if (absent > days) absent = days;

            var fraction = (days - absent) / days;
            var basic = Math.Round((decimal)p["Basic"] * fraction, 2);
            var hra = Math.Round((decimal)p["Hra"] * fraction, 2);
            var other = Math.Round((decimal)p["OtherAllowance"] * fraction, 2);
            var gross = basic + hra + other;
            var pf = Math.Round(basic * (decimal)p["PfPercent"] / 100, 2);
            var tax = gross > 0 ? (decimal)p["ProfTax"] : 0;
            var otherDed = gross > 0 ? (decimal)p["OtherDeduction"] : 0;
            var net = Math.Max(0, gross - pf - tax - otherDed);

            Db.Execute(@"UPDATE Payroll SET DaysInMonth=@d, AbsentDays=@a, Gross=@g, Basic=@b, Hra=@h, OtherAllowance=@o, Pf=@pf, ProfTax=@pt,
                OtherDeduction=@od, Net=@n WHERE UserId=@u AND MonthStart=@m;
                IF @@ROWCOUNT=0 INSERT INTO Payroll(UserId,MonthStart,DaysInMonth,AbsentDays,Gross,Basic,Hra,OtherAllowance,Pf,ProfTax,OtherDeduction,Net)
                VALUES(@u,@m,@d,@a,@g,@b,@h,@o,@pf,@pt,@od,@n)",
                "@u", userId, "@m", monthStart, "@d", days, "@a", absent, "@g", gross, "@b", basic, "@h", hra, "@o", other,
                "@pf", pf, "@pt", tax, "@od", otherDed, "@n", net);
            written++;
        }
        return written;
    }
}
