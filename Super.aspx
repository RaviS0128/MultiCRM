<%@ Page Language="C#" MasterPageFile="~/Super.master" CodeFile="Super.aspx.cs" Inherits="SuperPageMain" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Companies</h2>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <asp:Panel ID="pnlCreds" runat="server" Visible="false" CssClass="card creds">
        <b class="title">Give these login details to the company (the password is shown only now)</b>
        <table>
            <tr><th>Company</th><td><asp:Literal ID="litCredCompany" runat="server" Mode="Encode" /></td></tr>
            <tr><th>Company code</th><td><b><asp:Literal ID="litCredCode" runat="server" Mode="Encode" /></b></td></tr>
            <tr><th>Login page</th><td><asp:Literal ID="litCredUrl" runat="server" Mode="Encode" /></td></tr>
            <tr><th>Admin email</th><td><asp:Literal ID="litCredEmail" runat="server" Mode="Encode" /></td></tr>
            <tr><th>Temporary password</th><td><b><asp:Literal ID="litCredPassword" runat="server" Mode="Encode" /></b></td></tr>
        </table>
        <p class="mute">They sign in with the code, email and password above, and are asked to choose their own password on first login.</p>
        <input type="button" value="Print" onclick="window.print()" />
    </asp:Panel>
    <div class="card noprint">
        <asp:Panel runat="server" DefaultButton="btnAdd">
            <b class="title">Add company</b>
            <asp:TextBox ID="txtCompany" runat="server" placeholder="Company name" MaxLength="200" />
            <asp:TextBox ID="txtContact" runat="server" placeholder="Contact person" MaxLength="100" />
            <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" placeholder="Admin email (their login)" MaxLength="200" />
            <asp:TextBox ID="txtPhone" runat="server" placeholder="Phone" MaxLength="50" />
            <label>Access until (optional) <asp:TextBox ID="txtExpires" runat="server" TextMode="Date" /></label>
            <asp:Button ID="btnAdd" runat="server" Text="Create company" OnClick="Add" />
        </asp:Panel>
    </div>
    <asp:Panel ID="pnlEdit" runat="server" Visible="false" CssClass="card noprint">
        <b class="title">Edit <asp:Literal ID="litEditName" runat="server" Mode="Encode" /></b>
        <asp:HiddenField ID="hfId" runat="server" />
        <label><asp:CheckBox ID="chkActive" runat="server" /> Active (untick to block all logins and incoming enquiries)</label>
        <label>Access until (empty = no end date) <asp:TextBox ID="txtEditExpires" runat="server" TextMode="Date" /></label>
        <label>Notes <asp:TextBox ID="txtNotes" runat="server" MaxLength="500" /></label>
        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="SaveEdit" />
        <asp:Button ID="btnResetAdmin" runat="server" Text="Reset admin password" OnClick="ResetAdmin" OnClientClick="return confirm('Create a new temporary password for this company admin?');" />
        <asp:Button ID="btnCancel" runat="server" Text="Close" OnClick="CloseEdit" CausesValidation="false" />
    </asp:Panel>
    <div class="card noprint">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id" OnRowCommand="RowCmd" EmptyDataText="No companies yet.">
            <Columns>
                <asp:BoundField DataField="Code" HeaderText="Code" />
                <asp:BoundField DataField="CompanyName" HeaderText="Company" />
                <asp:BoundField DataField="ContactName" HeaderText="Contact" />
                <asp:BoundField DataField="Email" HeaderText="Email" />
                <asp:BoundField DataField="Users" HeaderText="Users" />
                <asp:BoundField DataField="Leads" HeaderText="Leads" />
                <asp:BoundField DataField="Status" HeaderText="Status" />
                <asp:BoundField DataField="ExpiresOn" HeaderText="Until" DataFormatString="{0:dd MMM yyyy}" NullDisplayText="-" />
                <asp:ButtonField CommandName="edit" Text="Edit" />
            </Columns>
        </asp:GridView>
    </div>
    <div class="card noprint">
        <asp:Panel runat="server" DefaultButton="btnPass">
            <b class="title">Change your password</b>
            <asp:TextBox ID="txtOld" runat="server" TextMode="Password" placeholder="Current password" />
            <asp:TextBox ID="txtNew" runat="server" TextMode="Password" placeholder="New password (8+)" autocomplete="new-password" />
            <asp:Button ID="btnPass" runat="server" Text="Change password" OnClick="ChangePassword" />
        </asp:Panel>
    </div>
</asp:Content>
