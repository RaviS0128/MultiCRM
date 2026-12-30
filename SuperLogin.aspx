<%@ Page Language="C#" CodeFile="SuperLogin.aspx.cs" Inherits="SuperLoginPage" %>
<!DOCTYPE html>
<html>
<head runat="server"><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><title>Platform admin login</title><link rel="stylesheet" href="Site.css?v=7" /></head>
<body class="login-page">
<form id="form1" runat="server">
    <div class="login-box">
        <div class="login-hero">
            <span class="logo">SaaS</span>
            <h1>Platform admin</h1>
            <p>Create companies, give them their login, and keep every company's data separate.</p>
        </div>
        <div class="login">
            <h2>Super admin</h2>
            <p class="mute">Sign in to continue</p>
            <asp:Panel runat="server" DefaultButton="btnLogin">
                <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" placeholder="Email" />
                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" placeholder="Password" />
                <asp:Button ID="btnLogin" runat="server" Text="Login" OnClick="DoLogin" />
            </asp:Panel>
            <asp:Label ID="lblError" runat="server" CssClass="error" />
        </div>
    </div>
</form>
</body>
</html>
