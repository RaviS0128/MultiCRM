<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Notifications.aspx.cs" Inherits="NotificationsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Notifications</h2>
    <div class="card">
        <asp:Button ID="btnAll" runat="server" Text="Mark all as read" OnClick="MarkAll" />
        <asp:Repeater ID="rpt" runat="server" OnItemCommand="ItemCmd">
            <ItemTemplate>
                <div class='notif <%# (bool)Eval("IsRead") ? "" : "unread" %>'>
                    <asp:LinkButton runat="server" CommandName="open" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" Text='<%# Server.HtmlEncode((string)Eval("Title")) %>' />
                    <span class="when"><%#: BasePage.Local(Eval("CreatedAt")) %></span>
                </div>
            </ItemTemplate>
        </asp:Repeater>
        <asp:Label ID="lblEmpty" runat="server" CssClass="mute" Text="No notifications yet." Visible="false" />
    </div>
</asp:Content>
