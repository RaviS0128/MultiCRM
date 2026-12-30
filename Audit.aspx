<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Audit.aspx.cs" Inherits="AuditPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Audit log</h2>
    <div class="card">
        <asp:DropDownList ID="ddlUser" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Show" />
        <asp:DropDownList ID="ddlAction" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Show" />
        <asp:TextBox ID="txtSearch" runat="server" placeholder="Search details" MaxLength="100" />
        <asp:Button ID="btnSearch" runat="server" Text="Search" OnClick="Show" />
        <span class="mute">Latest 300 entries. Times are India time.</span>
    </div>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="Nothing logged yet.">
            <Columns>
                <asp:TemplateField HeaderText="When"><ItemTemplate><%#: BasePage.Local(Eval("CreatedAt")) %></ItemTemplate></asp:TemplateField>
                <asp:BoundField DataField="UserName" HeaderText="User" />
                <asp:BoundField DataField="Action" HeaderText="Action" />
                <asp:BoundField DataField="Entity" HeaderText="Item" />
                <asp:BoundField DataField="Detail" HeaderText="Details" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
