<%@ Page Language="C#" CodeFile="ResetPassword.aspx.cs" Inherits="ResetPasswordPage" %>
<!DOCTYPE html>
<html>
<head runat="server"><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><meta name="referrer" content="no-referrer" /><title>Set new password</title><link rel="stylesheet" href="Site.css?v=6" /></head>
<body class="login-page">
<form id="form1" runat="server">
    <div class="login-box">
        <div class="login-hero">
            <span class="logo">CRM</span>
            <h1>New password</h1>
            <p>Choose a password of at least 8 characters.</p>
        </div>
        <div class="login">
            <h2>Set a new password</h2>
            <asp:Panel ID="pnlForm" runat="server" DefaultButton="btnSave">
                <asp:TextBox ID="txtNew" runat="server" TextMode="Password" placeholder="New password (8+)" autocomplete="new-password" />
                <asp:TextBox ID="txtConfirm" runat="server" TextMode="Password" placeholder="Repeat password" autocomplete="new-password" />
                <asp:Button ID="btnSave" runat="server" Text="Save password" OnClick="Save" />
            </asp:Panel>
            <asp:Label ID="lblMessage" runat="server" CssClass="error" />
            <div class="login-extra"><a href="Login.aspx">Back to login</a></div>
        </div>
    </div>
</form>
</body>
</html>
