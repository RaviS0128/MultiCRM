<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Targets.aspx.cs" Inherits="TargetsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Sales target</h2>
    <asp:Panel runat="server" CssClass="card" DefaultButton="btnShow">
        Month <asp:TextBox ID="txtMonth" runat="server" TextMode="Month" />
        <asp:Button ID="btnShow" runat="server" Text="Show" OnClick="Show" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </asp:Panel>
    <asp:Panel ID="pnlSet" runat="server" CssClass="card" DefaultButton="btnSave">
        <b class="title">Set target (for the month selected above)</b><br />
        <asp:DropDownList ID="ddlUser" runat="server" />
        <asp:TextBox ID="txtAmount" runat="server" placeholder="Sales amount (Rs)" />
        <asp:TextBox ID="txtDeals" runat="server" placeholder="Number of deals" TextMode="Number" />
        <asp:Button ID="btnSave" runat="server" Text="Save target" OnClick="Save" />
    </asp:Panel>
    <div class="card">
        <p class="mute">Achieved = Value of leads Won in that month, credited to the lead owner.</p>
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None">
            <Columns>
                <asp:BoundField DataField="Name" HeaderText="Member" />
                <asp:BoundField DataField="Target" HeaderText="Target (Rs)" DataFormatString="{0:N0}" />
                <asp:BoundField DataField="Achieved" HeaderText="Achieved (Rs)" DataFormatString="{0:N0}" />
                <asp:BoundField DataField="Percent" HeaderText="%" DataFormatString="{0:0}%" NullDisplayText="-" />
                <asp:BoundField DataField="TargetDeals" HeaderText="Target deals" />
                <asp:BoundField DataField="Deals" HeaderText="Deals won" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
