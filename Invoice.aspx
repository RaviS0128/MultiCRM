<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Invoice.aspx.cs" Inherits="InvoicePage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="noprint">
        <input type="button" value="Print" onclick="window.print()" />
        <asp:Button ID="btnPdf" runat="server" Text="Download PDF" OnClick="DownloadPdf" CausesValidation="false" />
        <asp:TextBox ID="txtMailTo" runat="server" TextMode="Email" placeholder="Client email" MaxLength="200" />
        <asp:Button ID="btnMail" runat="server" Text="Email PDF to client" OnClick="EmailPdf" />
        <asp:Button ID="btnCancel" runat="server" Text="Cancel invoice" CssClass="danger" OnClick="CancelInvoice"
            OnClientClick="return confirm('Cancel this invoice?');" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </div>
    <div class="card">
        <h2><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h2>
        <p style="white-space:pre-line"><asp:Literal ID="litSeller" runat="server" Mode="Encode" /></p>
        <p style="white-space:pre-line"><asp:Literal ID="litClient" runat="server" Mode="Encode" /></p>
        <asp:GridView ID="gvItems" runat="server" AutoGenerateColumns="false" GridLines="None">
            <Columns>
                <asp:BoundField DataField="Description" HeaderText="Item" />
                <asp:BoundField DataField="Sac" HeaderText="SAC" />
                <asp:BoundField DataField="Qty" HeaderText="Qty" DataFormatString="{0:0.##}" />
                <asp:BoundField DataField="Rate" HeaderText="Rate" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Amount" HeaderText="Amount" DataFormatString="{0:N2}" />
            </Columns>
        </asp:GridView>
        <p style="white-space:pre-line"><asp:Literal ID="litTotal" runat="server" Mode="Encode" /></p>
    </div>
    <div class="card noprint">
        <b class="title">Payments</b>
        <asp:Panel ID="pnlPay" runat="server" DefaultButton="btnPay">
            <asp:TextBox ID="txtAmount" runat="server" placeholder="Amount" />
            <asp:TextBox ID="txtPaidOn" runat="server" TextMode="Date" />
            <asp:DropDownList ID="ddlMethod" runat="server">
                <asp:ListItem>UPI</asp:ListItem><asp:ListItem>Bank transfer</asp:ListItem><asp:ListItem>Cash</asp:ListItem>
                <asp:ListItem>Cheque</asp:ListItem><asp:ListItem>Card</asp:ListItem>
            </asp:DropDownList>
            <asp:TextBox ID="txtRef" runat="server" placeholder="Reference / UTR no." MaxLength="100" />
            <asp:Button ID="btnPay" runat="server" Text="Record payment" OnClick="Pay" />
        </asp:Panel>
        <asp:GridView ID="gvPay" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id"
            OnRowCommand="DeletePayment" EmptyDataText="No payments yet.">
            <Columns>
                <asp:BoundField DataField="PaidOn" HeaderText="Date" DataFormatString="{0:dd MMM yyyy}" />
                <asp:BoundField DataField="Amount" HeaderText="Amount" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Method" HeaderText="Method" />
                <asp:BoundField DataField="Reference" HeaderText="Reference" />
                <asp:ButtonField CommandName="remove" Text="Remove" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
