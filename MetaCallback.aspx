<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="MetaCallback.aspx.cs" Inherits="MetaCallbackPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Connect with Facebook</h2>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <asp:Panel ID="pnlPick" runat="server" Visible="false" CssClass="card">
        <b class="title">Choose the Page to connect</b>
        <asp:HiddenField ID="hfBlob" runat="server" />
        <asp:DropDownList ID="ddlPages" runat="server" />
        <asp:Button ID="btnConnect" runat="server" Text="Connect this Page" OnClick="ConnectPage" />
        <p class="mute">A linked Instagram professional account is connected too. Enquiries arrive in this company only.</p>
    </asp:Panel>
    <p><a href="Settings.aspx">Back to Settings</a></p>
</asp:Content>
