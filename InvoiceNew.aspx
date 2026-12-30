<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="InvoiceNew.aspx.cs" Inherits="InvoiceNewPage" %>
<%@ Register Src="~/ItemRows.ascx" TagPrefix="uc" TagName="ItemRows" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>New invoice</h2>
    <asp:Panel runat="server" CssClass="card" DefaultButton="btnCreate">
        <asp:TextBox ID="txtClient" runat="server" placeholder="Client name" MaxLength="200" />
        <asp:TextBox ID="txtAddress" runat="server" placeholder="Client address" MaxLength="500" Width="40%" />
        <asp:TextBox ID="txtGstin" runat="server" placeholder="Client GSTIN" MaxLength="20" /><br />
        Date <asp:TextBox ID="txtDate" runat="server" TextMode="Date" />
        Due date <asp:TextBox ID="txtDue" runat="server" TextMode="Date" />
        <uc:ItemRows ID="items" runat="server" />
        Tax % <asp:TextBox ID="txtTax" runat="server" Width="70" />
        <asp:CheckBox ID="chkInter" runat="server" Text="Client in another state (IGST)" />
        <asp:TextBox ID="txtTerms" runat="server" placeholder="Terms" MaxLength="1000" Width="40%" />
        <asp:Button ID="btnCreate" runat="server" Text="Create invoice" OnClick="Create" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </asp:Panel>
</asp:Content>
