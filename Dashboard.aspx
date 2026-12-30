<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Dashboard.aspx.cs" Inherits="DashboardPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Dashboard</h2>
    <asp:Timer ID="tmr" runat="server" OnTick="Refresh" />
    <asp:UpdatePanel ID="up" runat="server">
    <Triggers><asp:AsyncPostBackTrigger ControlID="tmr" EventName="Tick" /></Triggers>
    <ContentTemplate>
        <div class="stats kpi">
            <asp:Repeater ID="rptCards" runat="server">
                <ItemTemplate><div class="card"><%#: Eval("Key") %><b><%#: Eval("Value") %></b></div></ItemTemplate>
            </asp:Repeater>
        </div>
        <div class="grid2">
        <div class="card"><b class="title">Pipeline</b>
            <asp:Repeater ID="rptStages" runat="server">
                <ItemTemplate>
                    <div class="bar"><span><%#: Eval("Stage") %></span><div><i style='width:<%# Eval("Percent") %>%'></i></div><span><%# Eval("Total") %></span></div>
                </ItemTemplate>
            </asp:Repeater>
        </div>
        <div class="card"><b class="title">Today's and earlier pending follow-ups</b>
            <asp:GridView ID="gvFollow" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="Nothing pending.">
                <Columns>
                    <asp:TemplateField HeaderText="When"><ItemTemplate><%#: BasePage.Local(Eval("DueAt")) %></ItemTemplate></asp:TemplateField>
                    <asp:TemplateField HeaderText="Lead"><ItemTemplate><a href='Lead.aspx?id=<%# Eval("LeadId") %>'><%#: Eval("Name") %></a></ItemTemplate></asp:TemplateField>
                    <asp:BoundField DataField="Task" HeaderText="Task" />
                </Columns>
            </asp:GridView>
        </div>
        </div>
        <div class="card"><b class="title">New leads</b>
            <asp:GridView ID="gvNew" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No leads.">
                <Columns>
                    <asp:TemplateField HeaderText="Lead"><ItemTemplate><a href='Lead.aspx?id=<%# Eval("Id") %>'><%#: Eval("Name") %></a></ItemTemplate></asp:TemplateField>
                    <asp:BoundField DataField="Source" HeaderText="Source" />
                    <asp:BoundField DataField="Stage" HeaderText="Stage" />
                    <asp:TemplateField HeaderText="Received on"><ItemTemplate><%#: BasePage.Local(Eval("CreatedAt")) %></ItemTemplate></asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
