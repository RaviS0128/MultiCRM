<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Inventory.aspx.cs" Inherits="InventoryPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Inventory</h2>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <div class="stats kpi">
        <div class="card">Products<b><asp:Literal ID="litCount" runat="server" /></b></div>
        <div class="card">Low stock<b><asp:Literal ID="litLow" runat="server" /></b></div>
        <div class="card">Stock value (at cost)<b><asp:Literal ID="litValue" runat="server" /></b></div>
    </div>
    <asp:Panel ID="pnlProduct" runat="server" CssClass="card settings" DefaultButton="btnSaveProduct">
        <b class="title"><asp:Literal ID="litFormTitle" runat="server" Text="Add product" /></b>
        <asp:HiddenField ID="hfEdit" runat="server" Value="0" />
        <label>Name <asp:TextBox ID="txtName" runat="server" MaxLength="200" /></label>
        <label>SKU / code <asp:TextBox ID="txtSku" runat="server" MaxLength="40" /></label>
        <label>Unit <asp:TextBox ID="txtUnit" runat="server" MaxLength="20" Text="pcs" /></label>
        <label>HSN <asp:TextBox ID="txtHsn" runat="server" MaxLength="20" /></label>
        <label>Sale price <asp:TextBox ID="txtSale" runat="server" /></label>
        <label>Cost price <asp:TextBox ID="txtCost" runat="server" /></label>
        <label>Reorder level (alert when stock is at or below) <asp:TextBox ID="txtReorder" runat="server" Text="0" /></label>
        <label><asp:Literal ID="litOpeningLabel" runat="server" Text="Opening stock" /> <asp:TextBox ID="txtOpening" runat="server" Text="0" /></label>
        <label><asp:CheckBox ID="chkTracked" runat="server" Checked="true" /> Track stock (invoices reduce it when an item has this exact name)</label>
        <asp:Button ID="btnSaveProduct" runat="server" Text="Save product" OnClick="SaveProduct" />
        <asp:Button ID="btnCancelEdit" runat="server" Text="Cancel" OnClick="CancelEdit" CausesValidation="false" Visible="false" />
    </asp:Panel>
    <asp:Panel ID="pnlMove" runat="server" CssClass="card" DefaultButton="btnMove">
        <b class="title">Stock in / adjustment</b>
        <asp:DropDownList ID="ddlProduct" runat="server" />
        <asp:DropDownList ID="ddlKind" runat="server">
            <asp:ListItem Value="purchase" Text="Purchase (stock in)" />
            <asp:ListItem Value="return" Text="Customer return (stock in)" />
            <asp:ListItem Value="adjust+" Text="Adjustment: add" />
            <asp:ListItem Value="adjust-" Text="Adjustment: remove (damage, loss)" />
        </asp:DropDownList>
        <asp:TextBox ID="txtQty" runat="server" placeholder="Quantity" Width="100" />
        <asp:TextBox ID="txtNote" runat="server" placeholder="Note (supplier, bill no)" MaxLength="300" />
        <asp:Button ID="btnMove" runat="server" Text="Add" OnClick="AddMovement" />
    </asp:Panel>
    <div class="card">
        <asp:CheckBox ID="chkLowOnly" runat="server" Text="Low stock only" AutoPostBack="true" OnCheckedChanged="Filter" />
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id" OnRowCommand="RowCommand" EmptyDataText="No products yet.">
            <Columns>
                <asp:BoundField DataField="Sku" HeaderText="SKU" />
                <asp:BoundField DataField="Name" HeaderText="Product" />
                <asp:BoundField DataField="Unit" HeaderText="Unit" />
                <asp:BoundField DataField="Stock" HeaderText="In stock" DataFormatString="{0:0.##}" />
                <asp:BoundField DataField="ReorderLevel" HeaderText="Reorder at" DataFormatString="{0:0.##}" />
                <asp:BoundField DataField="SalePrice" HeaderText="Sale price" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="CostPrice" HeaderText="Cost price" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="State" HeaderText="Status" />
                <asp:TemplateField>
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CommandName="history" CommandArgument="<%# Container.DataItemIndex %>" Text="History" CausesValidation="false" />
                        <asp:LinkButton runat="server" CommandName="edit" CommandArgument="<%# Container.DataItemIndex %>" Text="Edit" CausesValidation="false" />
                        <asp:LinkButton runat="server" CommandName="toggle" CommandArgument="<%# Container.DataItemIndex %>" Text='<%# (bool)Eval("Active") ? "Deactivate" : "Activate" %>' CausesValidation="false" />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
    <asp:Panel ID="pnlHistory" runat="server" CssClass="card" Visible="false">
        <b class="title"><asp:Literal ID="litHistoryTitle" runat="server" /></b>
        <asp:GridView ID="gvHistory" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No movements.">
            <Columns>
                <asp:BoundField DataField="Created" HeaderText="Date (UTC)" />
                <asp:BoundField DataField="Kind" HeaderText="Type" />
                <asp:BoundField DataField="Qty" HeaderText="Quantity" DataFormatString="{0:+0.##;-0.##}" />
                <asp:BoundField DataField="Note" HeaderText="Note" />
                <asp:BoundField DataField="UserName" HeaderText="By" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
