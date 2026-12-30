<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Quotes.aspx.cs" Inherits="QuotesPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Quotations</h2>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="Create quotations from a lead page.">
            <Columns>
                <asp:HyperLinkField DataTextField="Id" DataTextFormatString="Q-{0}" DataNavigateUrlFields="Id" DataNavigateUrlFormatString="Quote.aspx?id={0}" HeaderText="No." />
                <asp:BoundField DataField="Name" HeaderText="Lead" />
                <asp:BoundField DataField="Status" HeaderText="Status" />
                <asp:BoundField DataField="Total" HeaderText="Total (Rs)" DataFormatString="{0:N2}" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
