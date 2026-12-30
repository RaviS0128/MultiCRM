<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Tickets.aspx.cs" Inherits="TicketsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Support tickets</h2>
    <asp:Panel runat="server" CssClass="card" DefaultButton="btnCreate">
        <b class="title">New ticket</b><br />
        <asp:DropDownList ID="ddlLead" runat="server" />
        <asp:TextBox ID="txtSubject" runat="server" placeholder="Problem title" MaxLength="200" Width="40%" />
        <asp:DropDownList ID="ddlPriority" runat="server">
            <asp:ListItem>Low</asp:ListItem><asp:ListItem Selected="True">Medium</asp:ListItem><asp:ListItem>High</asp:ListItem>
        </asp:DropDownList><br />
        <asp:TextBox ID="txtDescription" runat="server" TextMode="MultiLine" Rows="3" Width="80%" MaxLength="2000" />
        <asp:Button ID="btnCreate" runat="server" Text="Create ticket" OnClick="Create" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </asp:Panel>
    <div class="card">
        <asp:DropDownList ID="ddlStatus" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filter">
            <asp:ListItem Value="active">Open and in progress</asp:ListItem><asp:ListItem>Open</asp:ListItem><asp:ListItem>In Progress</asp:ListItem>
            <asp:ListItem>Resolved</asp:ListItem><asp:ListItem>Closed</asp:ListItem><asp:ListItem Value="">All</asp:ListItem>
        </asp:DropDownList>
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No tickets.">
            <Columns>
                <asp:HyperLinkField DataTextField="Id" DataTextFormatString="T-{0}" DataNavigateUrlFields="Id" DataNavigateUrlFormatString="Ticket.aspx?id={0}" HeaderText="No." />
                <asp:BoundField DataField="Subject" HeaderText="Title" />
                <asp:BoundField DataField="Customer" HeaderText="Customer" />
                <asp:BoundField DataField="Priority" HeaderText="Priority" />
                <asp:BoundField DataField="Status" HeaderText="Status" />
                <asp:BoundField DataField="Assigned" HeaderText="Assigned" />
                <asp:TemplateField HeaderText="Created"><ItemTemplate><%#: BasePage.Local(Eval("CreatedAt")) %></ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
