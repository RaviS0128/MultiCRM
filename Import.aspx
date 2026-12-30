<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Import.aspx.cs" Inherits="ImportPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Data import</h2>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <asp:Panel ID="pnlUpload" runat="server" CssClass="card">
        <b class="title">Step 1: choose what to import and the file</b>
        <p class="mute">Works with CSV files from Excel ("CSV UTF-8"), Zoho, HubSpot, LeadSquared, IndiaMART, Google Contacts and similar exports. The first line must be the column headings. Up to 5,000 rows at a time. In the next step you match your columns to the CRM fields.</p>
        <asp:DropDownList ID="ddlEntity" runat="server">
            <asp:ListItem Value="leads" Text="Leads / contacts" />
            <asp:ListItem Value="services" Text="Services" />
            <asp:ListItem Value="products" Text="Products (inventory, with opening stock)" />
        </asp:DropDownList>
        <asp:FileUpload ID="fu" runat="server" accept=".csv" />
        <asp:Button ID="btnNext" runat="server" Text="Next: match columns" OnClick="ReadFile" />
    </asp:Panel>
    <asp:Panel ID="pnlMap" runat="server" CssClass="card" Visible="false">
        <b class="title">Step 2: match your columns</b>
        <p class="mute"><asp:Literal ID="litInfo" runat="server" /></p>
        <asp:Repeater ID="rpt" runat="server">
            <HeaderTemplate><table class="grid"><tr><th>CRM field</th><th>Your column</th></tr></HeaderTemplate>
            <ItemTemplate>
                <tr>
                    <td><asp:HiddenField ID="hfKey" runat="server" Value='<%# Eval("Key") %>' /><%# Eval("Label") %></td>
                    <td><asp:DropDownList ID="ddlColumn" runat="server" /></td>
                </tr>
            </ItemTemplate>
            <FooterTemplate></table></FooterTemplate>
        </asp:Repeater>
        <asp:Panel ID="pnlLeadOptions" runat="server">
            <p>Assign leads to <asp:DropDownList ID="ddlOwner" runat="server" /> when there is no matching owner in the file.
               Source for leads without one: <asp:TextBox ID="txtSource" runat="server" Text="import" MaxLength="20" Width="120" /></p>
        </asp:Panel>
        <b>Preview (first 5 rows)</b>
        <asp:Literal ID="litPreview" runat="server" />
        <p>
            <asp:Button ID="btnImport" runat="server" Text="Import" OnClick="DoImport" OnClientClick="this.disabled=true;this.value='Importing...';" UseSubmitBehavior="false" />
            <asp:Button ID="btnCancel" runat="server" Text="Cancel" OnClick="Cancel" CausesValidation="false" />
        </p>
    </asp:Panel>
    <asp:Panel ID="pnlDone" runat="server" CssClass="card" Visible="false">
        <b class="title">Import result</b>
        <asp:Literal ID="litResult" runat="server" />
        <p><asp:Button ID="btnAgain" runat="server" Text="Import another file" OnClick="Cancel" CausesValidation="false" /></p>
    </asp:Panel>
</asp:Content>
