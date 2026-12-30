<%@ Control Language="C#" CodeFile="ItemRows.ascx.cs" Inherits="ItemRows" %>
<div class="items">
    <asp:HiddenField ID="hfServices" runat="server" />
    <asp:Repeater ID="rpt" runat="server">
        <ItemTemplate>
            <div class="item">
                <asp:DropDownList ID="ddlService" runat="server" CssClass="svc" />
                <asp:TextBox ID="txtDesc" runat="server" CssClass="desc" placeholder="Service / item" MaxLength="300" Width="35%" />
                <asp:TextBox ID="txtSac" runat="server" CssClass="sac" placeholder="SAC" MaxLength="20" Width="80" />
                <asp:TextBox ID="txtQty" runat="server" CssClass="qty" placeholder="Qty" Width="70" />
                <asp:TextBox ID="txtRate" runat="server" CssClass="rate" placeholder="Rate" Width="110" />
            </div>
        </ItemTemplate>
    </asp:Repeater>
</div>
