<%@ Page Language="C#" CodeFile="ForgotPassword.aspx.cs" Inherits="ForgotPasswordPage" %>
<!DOCTYPE html>
<html>
<head runat="server"><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><meta name="referrer" content="no-referrer" /><title>Forgot password</title><link rel="stylesheet" href="Site.css?v=6" /></head>
<body class="login-page">
<form id="form1" runat="server">
    <div class="login-box">
        <div class="login-hero">
            <span class="logo">CRM</span>
            <h1>Reset your password</h1>
            <p>We will email you a link that works for one hour.</p>
        </div>
        <div class="login">
            <h2>Forgot password?</h2>
            <p class="mute">Enter your company code and account email</p>
            <asp:Panel runat="server" DefaultButton="btnSend">
                <asp:TextBox ID="txtCompany" runat="server" placeholder="Company code" MaxLength="20" autocomplete="off" />
                <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" placeholder="Email" MaxLength="200" />
                <asp:Button ID="btnSend" runat="server" Text="Send reset link" OnClick="Send" />
            </asp:Panel>
            <asp:Label ID="lblMessage" runat="server" CssClass="error" />
            <div class="login-extra"><a href="Login.aspx">Back to login</a></div>
        </div>
    </div>
</form>
</body>
</html>
