<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="SmsTemplates.aspx.cs" Inherits="SmsTemplatesPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>SMS templates</h2>
    <asp:Panel runat="server" CssClass="card" DefaultButton="btnAdd">
        <asp:TextBox ID="txtTitle" runat="server" placeholder="Name" MaxLength="100" />
        <asp:TextBox ID="txtDlt" runat="server" placeholder="DLT Template ID" MaxLength="50" />
        <asp:TextBox ID="txtBody" runat="server" placeholder="DLT-approved text, use {name} for the name" MaxLength="1000" Width="60%" />
        <asp:Button ID="btnAdd" runat="server" Text="Add" OnClick="Add" />
    </asp:Panel>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id"
            OnRowCommand="Remove" EmptyDataText="No templates yet.">
            <Columns>
                <asp:BoundField DataField="Title" HeaderText="Name" />
                <asp:BoundField DataField="DltTemplateId" HeaderText="DLT ID" />
                <asp:BoundField DataField="Body" HeaderText="Text" />
                <asp:ButtonField CommandName="remove" Text="Remove" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
