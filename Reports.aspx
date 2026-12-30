<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Reports.aspx.cs" Inherits="ReportsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Reports</h2>
    <div class="card"><b class="title">By stage</b><asp:GridView ID="gvStage" runat="server" GridLines="None" EmptyDataText="No data." /></div>
    <div class="card"><b class="title">By source</b><asp:GridView ID="gvSource" runat="server" GridLines="None" EmptyDataText="No data." /></div>
    <div class="card"><b class="title">Billing by month</b><asp:GridView ID="gvBilling" runat="server" GridLines="None" EmptyDataText="No data." /></div>
    <div class="card"><b class="title">Team performance</b><asp:GridView ID="gvTeam" runat="server" GridLines="None" EmptyDataText="No data." /></div>
</asp:Content>
