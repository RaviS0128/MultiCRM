<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Campaigns.aspx.cs" Inherits="CampaignsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>WhatsApp campaigns</h2>
    <asp:Panel ID="pnlOne" runat="server">
        <p>Keep this page open while sending. If you close it, the remaining messages pause; they resume when you open it again.</p>
        <asp:Timer ID="tmr" runat="server" Interval="3000" OnTick="Tick" />
        <asp:UpdatePanel ID="up" runat="server">
        <Triggers><asp:AsyncPostBackTrigger ControlID="tmr" EventName="Tick" /></Triggers>
        <ContentTemplate>
            <div class="card"><asp:Literal ID="litSummary" runat="server" Mode="Encode" /></div>
            <div class="card">
                <asp:GridView ID="gvPeople" runat="server" AutoGenerateColumns="false" GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="Name" HeaderText="Lead" />
                        <asp:BoundField DataField="Phone" HeaderText="Phone" />
                        <asp:BoundField DataField="Status" HeaderText="Status" />
                        <asp:BoundField DataField="Error" HeaderText="Error" />
                    </Columns>
                </asp:GridView>
            </div>
        </ContentTemplate>
        </asp:UpdatePanel>
        <asp:Button ID="btnStop" runat="server" Text="Stop remaining messages" CssClass="danger" OnClick="Stop" />
        <a href="Campaigns.aspx">All campaigns</a>
    </asp:Panel>
    <asp:Panel ID="pnlList" runat="server" CssClass="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No campaigns yet. Send one from the Conversion page.">
            <Columns>
                <asp:HyperLinkField DataTextField="Id" DataTextFormatString="C-{0}" DataNavigateUrlFields="Id" DataNavigateUrlFormatString="Campaigns.aspx?id={0}" HeaderText="No." />
                <asp:BoundField DataField="TemplateName" HeaderText="Template" />
                <asp:BoundField DataField="Total" HeaderText="Leads" />
                <asp:BoundField DataField="Failed" HeaderText="Fail" />
                <asp:BoundField DataField="Pending" HeaderText="Pending" />
                <asp:TemplateField HeaderText="When"><ItemTemplate><%#: BasePage.Local(Eval("CreatedAt")) %></ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
