<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Quote.aspx.cs" Inherits="QuotePage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <div class="noprint">
        <asp:DropDownList ID="ddlStatus" runat="server">
            <asp:ListItem>Draft</asp:ListItem><asp:ListItem>Sent</asp:ListItem>
            <asp:ListItem>Accepted</asp:ListItem><asp:ListItem>Rejected</asp:ListItem>
        </asp:DropDownList>
        <asp:Button ID="btnStatus" runat="server" Text="Save status" OnClick="SaveStatus" />
        <input type="button" value="Print" onclick="window.print()" />
        <asp:Button ID="btnPdf" runat="server" Text="Download PDF" OnClick="DownloadPdf" CausesValidation="false" />
        <asp:TextBox ID="txtMailTo" runat="server" TextMode="Email" placeholder="Client email" MaxLength="200" />
        <asp:Button ID="btnMail" runat="server" Text="Email PDF to client" OnClick="EmailPdf" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
        <asp:HyperLink ID="lnkInvoice" runat="server" Text="Create invoice from this quotation" />
    </div>
    <div class="card">
        <h2><%: CrmSettings.BusinessName %></h2>
        <p style="white-space:pre-line"><asp:Literal ID="litHead" runat="server" Mode="Encode" /></p>
        <asp:GridView ID="gvItems" runat="server" AutoGenerateColumns="false" GridLines="None">
            <Columns>
                <asp:BoundField DataField="Description" HeaderText="Item" />
                <asp:BoundField DataField="Qty" HeaderText="Qty" DataFormatString="{0:0.##}" />
                <asp:BoundField DataField="Rate" HeaderText="Rate" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Amount" HeaderText="Amount" DataFormatString="{0:N2}" />
            </Columns>
        </asp:GridView>
        <p style="white-space:pre-line"><asp:Literal ID="litTotal" runat="server" Mode="Encode" /></p>
    </div>
</asp:Content>
