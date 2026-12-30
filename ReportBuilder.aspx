<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="ReportBuilder.aspx.cs" Inherits="ReportBuilderPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Report builder</h2>
    <div class="card">
        <b class="title">Saved reports</b>
        <asp:DropDownList ID="ddlSaved" runat="server" />
        <asp:Button ID="btnLoad" runat="server" Text="Open" OnClick="LoadSaved" CausesValidation="false" />
        <asp:Button ID="btnDelete" runat="server" Text="Delete" OnClick="DeleteSaved" CausesValidation="false" OnClientClick="return confirm('Delete this saved report?');" />
    </div>
    <div class="card settings">
        <b class="title">1. Choose data</b>
        <asp:DropDownList ID="ddlSet" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ChangeSet" />
        <b class="title">2. Columns</b>
        <asp:CheckBoxList ID="cblFields" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" />
        <b class="title">3. Filters</b>
        <asp:Literal ID="litDate" runat="server" />
        <asp:TextBox ID="txtFrom" runat="server" TextMode="Date" /> to <asp:TextBox ID="txtTo" runat="server" TextMode="Date" />
        <asp:Literal ID="litF1" runat="server" /><asp:DropDownList ID="ddlF1" runat="server" />
        <asp:Literal ID="litF2" runat="server" /><asp:DropDownList ID="ddlF2" runat="server" />
        <asp:Literal ID="litF3" runat="server" /><asp:DropDownList ID="ddlF3" runat="server" />
        <b class="title">4. Summary (optional)</b>
        <label>Group by <asp:DropDownList ID="ddlGroup" runat="server" /></label>
        <p class="mute">With a grouping, the report shows one row per group with the number of rows and, where there is an amount, its total and average. Without it, the columns above are listed row by row (first 2,000 rows; the CSV has up to 20,000).</p>
        <asp:Button ID="btnRun" runat="server" Text="Run report" OnClick="Run" />
        <asp:Button ID="btnCsv" runat="server" Text="CSV export" OnClick="Export" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </div>
    <div class="card">
        <b class="title">Save this report</b>
        <asp:TextBox ID="txtName" runat="server" placeholder="Report name" MaxLength="100" />
        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="SaveReport" />
        <asp:Label ID="lblSaved" runat="server" CssClass="error" />
    </div>
    <div class="card">
        <asp:Literal ID="litCount" runat="server" />
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="true" GridLines="None" EmptyDataText="Run a report to see the result." />
    </div>
</asp:Content>
