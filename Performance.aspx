<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Performance.aspx.cs" Inherits="PerformancePage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Team performance</h2>
    <div class="card">
        <asp:Panel runat="server" DefaultButton="btnShow">
            From <asp:TextBox ID="txtFrom" runat="server" TextMode="Date" />
            to <asp:TextBox ID="txtTo" runat="server" TextMode="Date" />
            <asp:Button ID="btnShow" runat="server" Text="Show" OnClick="Show" />
            <asp:Button ID="btnExport" runat="server" Text="CSV export" OnClick="Export" />
        </asp:Panel>
        <asp:Label ID="lblError" runat="server" CssClass="error" />
        <p class="mute">Dates use India time. Leads received, lost and conversion count leads created in the period. Revenue and deals won count leads marked Won in the period. Target is shown only when the period is inside one month. Open and overdue follow-ups are the situation right now. First response is the average time from lead creation to the first reply or note by the team. Absent days come from Attendance (half day = 0.5).</p>
    </div>
    <div class="stats kpi">
        <div class="card">Leads received<b><asp:Literal ID="litLeads" runat="server" /></b></div>
        <div class="card">Deals won<b><asp:Literal ID="litWon" runat="server" /></b></div>
        <div class="card">Revenue won<b><asp:Literal ID="litRevenue" runat="server" /></b></div>
        <div class="card">Conversion %<b><asp:Literal ID="litRate" runat="server" /></b></div>
    </div>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No data.">
            <Columns>
                <asp:BoundField DataField="Rank" HeaderText="#" />
                <asp:BoundField DataField="Name" HeaderText="Member" />
                <asp:BoundField DataField="Received" HeaderText="Leads received" />
                <asp:BoundField DataField="WonCount" HeaderText="Deals won" />
                <asp:BoundField DataField="Lost" HeaderText="Lost" />
                <asp:BoundField DataField="Conversion" HeaderText="Conversion %" DataFormatString="{0:0.#}" />
                <asp:BoundField DataField="Revenue" HeaderText="Revenue won" DataFormatString="{0:N0}" />
                <asp:BoundField DataField="Target" HeaderText="Target" DataFormatString="{0:N0}" NullDisplayText="-" />
                <asp:BoundField DataField="Achieved" HeaderText="Target achieved %" DataFormatString="{0:0.#}" NullDisplayText="-" />
                <asp:BoundField DataField="OpenFollowUps" HeaderText="Open follow-ups" />
                <asp:BoundField DataField="Overdue" HeaderText="Overdue" />
                <asp:BoundField DataField="FirstResponse" HeaderText="First response (hours)" DataFormatString="{0:0.0}" NullDisplayText="-" />
                <asp:BoundField DataField="Absent" HeaderText="Absent days" DataFormatString="{0:0.#}" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
