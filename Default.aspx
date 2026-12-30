<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Default.aspx.cs" Inherits="LeadsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Leads</h2>
    <div class="card">
    <asp:Panel runat="server" DefaultButton="btnSearch">
        <asp:TextBox ID="txtSearch" runat="server" placeholder="Name / phone / email / service / tag" />
        <asp:DropDownList ID="ddlStage" runat="server" />
        <asp:DropDownList ID="ddlSource" runat="server">
            <asp:ListItem Value="" Text="All sources" />
            <asp:ListItem Value="facebook" Text="Facebook Messenger" />
            <asp:ListItem Value="leadad" Text="Facebook Lead Ad" />
            <asp:ListItem Value="instagram" Text="Instagram" />
            <asp:ListItem Value="whatsapp" Text="WhatsApp" />
            <asp:ListItem Value="indiamart" Text="IndiaMART" />
            <asp:ListItem Value="justdial" Text="JustDial" />
            <asp:ListItem Value="tradeindia" Text="TradeIndia" />
            <asp:ListItem Value="sulekha" Text="Sulekha" />
            <asp:ListItem Value="other" Text="Other portal" />
            <asp:ListItem Value="manual" Text="Manual" />
            <asp:ListItem Value="import" Text="Import" />
        </asp:DropDownList>
        <asp:Button ID="btnSearch" runat="server" Text="Search" OnClick="Search" />
        <asp:Button ID="btnExport" runat="server" Text="CSV export" OnClick="Export" />
    </asp:Panel>
    </div>
    <div class="card">
    <asp:Panel runat="server" DefaultButton="btnAdd">
        <b class="title">Add a lead manually</b><br />
        <asp:TextBox ID="txtName" runat="server" placeholder="Name" MaxLength="200" />
        <asp:TextBox ID="txtPhone" runat="server" placeholder="Phone" MaxLength="50" />
        <asp:TextBox ID="txtEmail" runat="server" placeholder="Email" MaxLength="200" />
        <asp:TextBox ID="txtService" runat="server" placeholder="Service" MaxLength="200" />
        <asp:Button ID="btnAdd" runat="server" Text="Add" OnClick="AddLead" />
        <asp:Label ID="lblError" runat="server" CssClass="error" />
    </asp:Panel>
    </div>
    <asp:Timer ID="tmr" runat="server" OnTick="AutoRefresh" />
    <asp:UpdatePanel ID="upLeads" runat="server">
    <Triggers><asp:AsyncPostBackTrigger ControlID="tmr" EventName="Tick" /></Triggers>
    <ContentTemplate>
    <div class="stats">
        <asp:Repeater ID="rptStages" runat="server">
            <ItemTemplate><div class="card"><%#: Eval("Stage") %><b><%#: Eval("Total") %></b></div></ItemTemplate>
        </asp:Repeater>
    </div>
    <div class="card">
        <asp:GridView ID="gvLeads" runat="server" AutoGenerateColumns="false" GridLines="None"
            AllowPaging="true" PageSize="25" OnPageIndexChanging="ChangePage" EmptyDataText="No leads.">
            <Columns>
                <asp:TemplateField HeaderText="Lead">
                    <ItemTemplate>
                        <a href='Lead.aspx?id=<%# Eval("Id") %>'><%#: Eval("Name") %></a>
                        <%# (int)Eval("Unread") > 0 ? "<b class='tag-new'>" + Eval("Unread") + " new</b>" : "" %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Phone" HeaderText="Phone" />
                <asp:BoundField DataField="Source" HeaderText="Source" />
                <asp:BoundField DataField="Stage" HeaderText="Stage" />
                <asp:BoundField DataField="Priority" HeaderText="Priority" />
                <asp:BoundField DataField="Owner" HeaderText="Owner" />
                <asp:TemplateField HeaderText="Last update">
                    <ItemTemplate><%#: BasePage.Local(Eval("UpdatedAt")) %></ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
    </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
