<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Users.aspx.cs" Inherits="UsersPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Team</h2>
    <div class="card">
    <asp:Panel runat="server" DefaultButton="btnAdd">
        <b class="title">Add member</b>
        <asp:TextBox ID="txtName" runat="server" placeholder="Name" MaxLength="100" />
        <asp:TextBox ID="txtEmail" runat="server" placeholder="Email" MaxLength="200" autocomplete="off" />
        <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" placeholder="Password (8+)" autocomplete="new-password" />
        <asp:DropDownList ID="ddlRole" runat="server"><asp:ListItem>agent</asp:ListItem><asp:ListItem>admin</asp:ListItem></asp:DropDownList>
        <div class="perm-list"><b>Permissions (agents only)</b><br />
            <asp:CheckBoxList ID="cblNew" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" />
        </div>
        <asp:Button ID="btnAdd" runat="server" Text="Add member" OnClick="Add" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </asp:Panel>
    </div>
    <asp:Panel ID="pnlEdit" runat="server" Visible="false" CssClass="card">
        <b class="title">Edit <asp:Literal ID="litEditName" runat="server" Mode="Encode" /></b>
        <asp:HiddenField ID="hfId" runat="server" />
        <div>Role <asp:DropDownList ID="ddlEditRole" runat="server"><asp:ListItem>agent</asp:ListItem><asp:ListItem>admin</asp:ListItem></asp:DropDownList></div>
        <div class="perm-list"><b>Permissions</b> (admins always have all)<br />
            <asp:CheckBoxList ID="cblEdit" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" />
        </div>
        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="SaveEdit" />
        <asp:Button ID="btnCancelEdit" runat="server" Text="Cancel" OnClick="CancelEdit" CausesValidation="false" />
        <hr />
        <b>Reset password</b>
        <asp:TextBox ID="txtNewPassword" runat="server" TextMode="Password" placeholder="New password (8+)" autocomplete="new-password" />
        <asp:Button ID="btnReset" runat="server" Text="Set new password" OnClick="ResetPassword" />
        <asp:Label ID="lblEdit" runat="server" CssClass="error" />
    </asp:Panel>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id" OnRowCommand="RowCmd">
            <Columns>
                <asp:BoundField DataField="Name" HeaderText="Name" />
                <asp:BoundField DataField="Email" HeaderText="Email" />
                <asp:BoundField DataField="Role" HeaderText="Role" />
                <asp:BoundField DataField="Permissions" HeaderText="Permissions" />
                <asp:CheckBoxField DataField="Active" HeaderText="Active" />
                <asp:ButtonField CommandName="toggle" Text="Enable / Disable" />
                <asp:ButtonField CommandName="edit" Text="Edit" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
