<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Customers.aspx.cs" Inherits="CustomersPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Customers</h2>
    <asp:Panel runat="server" CssClass="card" DefaultButton="btnSearch">
        <asp:TextBox ID="txtSearch" runat="server" placeholder="Name / phone / email" />
        <asp:Button ID="btnSearch" runat="server" Text="Search" OnClick="Search" />
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="Won leads appear here as customers.">
            <Columns>
                <asp:TemplateField HeaderText="Customer"><ItemTemplate><a href='Lead.aspx?id=<%# Eval("Id") %>'><%#: Eval("Name") %></a></ItemTemplate></asp:TemplateField>
                <asp:BoundField DataField="Phone" HeaderText="Phone" />
                <asp:BoundField DataField="Email" HeaderText="Email" />
                <asp:BoundField DataField="Billed" HeaderText="Bill" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Paid" HeaderText="Received" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Due" HeaderText="Balance" DataFormatString="{0:N2}" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
