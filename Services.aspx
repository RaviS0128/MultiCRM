<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Services.aspx.cs" Inherits="ServicesPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Services</h2>
    <asp:Panel ID="pnlEdit" runat="server" CssClass="card" DefaultButton="btnSave">
        <asp:HiddenField ID="hfId" runat="server" />
        <asp:TextBox ID="txtName" runat="server" placeholder="Service name" MaxLength="200" />
        <asp:TextBox ID="txtSac" runat="server" placeholder="SAC code" MaxLength="20" />
        <asp:TextBox ID="txtRate" runat="server" placeholder="Rate" />
        <asp:CheckBox ID="chkActive" runat="server" Text="Active" Checked="true" />
        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="Save" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </asp:Panel>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id"
            OnRowCommand="Edit" EmptyDataText="No services yet.">
            <Columns>
                <asp:BoundField DataField="Name" HeaderText="Service" />
                <asp:BoundField DataField="Sac" HeaderText="SAC" />
                <asp:BoundField DataField="Rate" HeaderText="Rate" DataFormatString="{0:N2}" />
                <asp:CheckBoxField DataField="Active" HeaderText="Active" />
                <asp:ButtonField CommandName="pick" Text="Edit" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
