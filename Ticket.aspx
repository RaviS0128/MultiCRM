<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Ticket.aspx.cs" Inherits="TicketPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h2>
    <div class="card">
        <p style="white-space:pre-line"><asp:Literal ID="litDetail" runat="server" Mode="Encode" /></p>
        Status <asp:DropDownList ID="ddlStatus" runat="server">
            <asp:ListItem>Open</asp:ListItem><asp:ListItem>In Progress</asp:ListItem>
            <asp:ListItem>Resolved</asp:ListItem><asp:ListItem>Closed</asp:ListItem>
        </asp:DropDownList>
        Assigned <asp:DropDownList ID="ddlAssigned" runat="server" />
        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="Save" />
    </div>
    <asp:Panel runat="server" CssClass="card" DefaultButton="btnNote">
        <b>Comments</b><br />
        <asp:TextBox ID="txtNote" runat="server" placeholder="What was done / what the customer said" MaxLength="2000" Width="70%" />
        <asp:Button ID="btnNote" runat="server" Text="Add" OnClick="AddNote" />
        <asp:Repeater ID="rpt" runat="server">
            <ItemTemplate><p><%#: Eval("Body") %><br /><span class="mute"><%#: Eval("Author") %> - <%#: BasePage.Local(Eval("CreatedAt")) %></span></p></ItemTemplate>
        </asp:Repeater>
    </asp:Panel>
</asp:Content>
