<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Attendance.aspx.cs" Inherits="AttendancePage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Attendance</h2>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <p class="mute">Days with no entry count as present. Absent (A) is an unpaid day, half day (H) is half unpaid, paid leave (L) and present (P) are paid. Payroll uses this.</p>
    <div class="card">
        <asp:Panel runat="server" DefaultButton="btnShow">
            <asp:DropDownList ID="ddlUser" runat="server" />
            <asp:TextBox ID="txtMonth" runat="server" TextMode="Month" />
            <asp:Button ID="btnShow" runat="server" Text="Show" OnClick="Show" />
        </asp:Panel>
    </div>
    <asp:Panel ID="pnlDays" runat="server" CssClass="card" Visible="false">
        <asp:HiddenField ID="hfUser" runat="server" />
        <asp:HiddenField ID="hfMonth" runat="server" />
        <asp:Repeater ID="rpt" runat="server">
            <HeaderTemplate><table class="grid"><tr><th>Date</th><th>Day</th><th>Status</th><th>Note</th></tr></HeaderTemplate>
            <ItemTemplate>
                <tr>
                    <td><asp:HiddenField ID="hfDate" runat="server" Value='<%# Eval("Date") %>' /><%# Eval("Date") %></td>
                    <td><%# Eval("Day") %></td>
                    <td><asp:DropDownList ID="ddlStatus" runat="server">
                        <asp:ListItem Value="" Text="(present)" /><asp:ListItem Value="P" Text="P - Present" /><asp:ListItem Value="A" Text="A - Absent" />
                        <asp:ListItem Value="H" Text="H - Half day" /><asp:ListItem Value="L" Text="L - Paid leave" />
                    </asp:DropDownList></td>
                    <td><asp:TextBox ID="txtNote" runat="server" MaxLength="200" Text='<%# Eval("Note") %>' /></td>
                </tr>
            </ItemTemplate>
            <FooterTemplate></table></FooterTemplate>
        </asp:Repeater>
        <asp:Button ID="btnSave" runat="server" Text="Save attendance" OnClick="Save" />
    </asp:Panel>
    <div class="card">
        <b class="title">Mark everyone present for a day</b>
        <asp:TextBox ID="txtDay" runat="server" TextMode="Date" />
        <asp:Button ID="btnAll" runat="server" Text="Mark present" OnClick="MarkAll" />
    </div>
    <div class="card">
        <b class="title">Month summary</b>
        <asp:Literal ID="litSummary" runat="server" />
    </div>
</asp:Content>
