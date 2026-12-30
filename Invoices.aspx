<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Invoices.aspx.cs" Inherits="InvoicesPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Invoices</h2>
    <p>Create a new invoice from a lead page or a quotation.</p>
    <div class="card">
        <asp:DropDownList ID="ddlStatus" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filter">
            <asp:ListItem Value="">All</asp:ListItem><asp:ListItem>Unpaid</asp:ListItem><asp:ListItem>Partial</asp:ListItem>
            <asp:ListItem>Paid</asp:ListItem><asp:ListItem>Cancelled</asp:ListItem>
        </asp:DropDownList>
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No invoices.">
            <Columns>
                <asp:TemplateField HeaderText="Invoice">
                    <ItemTemplate><a href='Invoice.aspx?id=<%# Eval("Id") %>'><%#: Eval("InvoiceNo") %></a></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="ClientName" HeaderText="Client" />
                <asp:BoundField DataField="InvoiceDate" HeaderText="Date" DataFormatString="{0:dd MMM yyyy}" />
                <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Paid" HeaderText="Received" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Balance" HeaderText="Balance" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Status" HeaderText="Status" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
