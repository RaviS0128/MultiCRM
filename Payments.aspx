<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Payments.aspx.cs" Inherits="PaymentsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Payments</h2>
    <p>To record a payment, open the invoice.</p>
    <div class="stats kpi">
        <div class="card">Total received<b>Rs <asp:Literal ID="litReceived" runat="server" /></b></div>
        <div class="card">Total due<b>Rs <asp:Literal ID="litDue" runat="server" /></b></div>
    </div>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No payments.">
            <Columns>
                <asp:BoundField DataField="PaidOn" HeaderText="Date" DataFormatString="{0:dd MMM yyyy}" />
                <asp:TemplateField HeaderText="Invoice">
                    <ItemTemplate><a href='Invoice.aspx?id=<%# Eval("InvoiceId") %>'><%#: Eval("InvoiceNo") %></a></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="ClientName" HeaderText="Client" />
                <asp:BoundField DataField="Amount" HeaderText="Amount" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Method" HeaderText="Method" />
                <asp:BoundField DataField="Reference" HeaderText="Reference" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
