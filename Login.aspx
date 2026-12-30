<%@ Page Language="C#" CodeFile="Login.aspx.cs" Inherits="LoginPage" %>
<!DOCTYPE html>
<html>
<head runat="server"><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><title>CRM Login</title><link rel="stylesheet" href="Site.css?v=6" /></head>
<body class="login-page">
<form id="form1" runat="server">
    <div class="login-box">
        <div class="login-hero">
            <span class="logo">CRM</span>
            <h1>Agency CRM</h1>
            <p>Turn Facebook, Instagram and WhatsApp enquiries into customers.</p>
            <ul>
                <li>Automatic lead capture</li>
                <li>Pipeline and follow-ups</li>
                <li>Quotations, invoices and payments</li>
            </ul>
        </div>
        <div class="login">
            <h2>Welcome back</h2>
            <p class="mute">Sign in to continue</p>
            <asp:TextBox ID="txtCompany" runat="server" placeholder="Company code" MaxLength="20" autocomplete="off" />
            <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" placeholder="Email" />
            <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" placeholder="Password" />
            <asp:Button ID="btnLogin" runat="server" Text="Login" OnClick="DoLogin" />
            <asp:Label ID="lblError" runat="server" CssClass="error" />
            <div class="login-extra"><a href="ForgotPassword.aspx">Forgot password?</a></div>
        </div>
    </div>
</form>
</body>
</html>
