<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Conversion.aspx.cs" Inherits="ConversionPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Conversion report</h2>
    <asp:Panel runat="server" CssClass="card" DefaultButton="btnShow">
        Lead received from <asp:TextBox ID="txtFrom" runat="server" TextMode="Date" />
        to <asp:TextBox ID="txtTo" runat="server" TextMode="Date" />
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
        <asp:DropDownList ID="ddlOwner" runat="server" />
        List:
        <asp:DropDownList ID="ddlShow" runat="server">
            <asp:ListItem Value="lost" Text="Lost" />
            <asp:ListItem Value="notwon" Text="All except Won" />
            <asp:ListItem Value="pending" Text="Pending (in discussion)" />
            <asp:ListItem Value="won" Text="Converted (Won)" />
            <asp:ListItem Value="all" Text="All" />
        </asp:DropDownList>
        <asp:Button ID="btnShow" runat="server" Text="Show" OnClick="Show" />
    </asp:Panel>
    <div class="stats kpi">
        <div class="card">Total<b><asp:LinkButton ID="lnkAll" runat="server" CommandArgument="all" OnClick="Pick" /></b></div>
        <div class="card">Converted (Won)<b><asp:LinkButton ID="lnkWon" runat="server" CommandArgument="won" OnClick="Pick" /></b></div>
        <div class="card">Not converted (Lost)<b><asp:LinkButton ID="lnkLost" runat="server" CommandArgument="lost" OnClick="Pick" /></b></div>
        <div class="card">Pending<b><asp:LinkButton ID="lnkPending" runat="server" CommandArgument="pending" OnClick="Pick" /></b></div>
        <div class="card">Conversion %<b><asp:Literal ID="litRate" runat="server" /></b><span class="mute">Won / Total</span></div>
    </div>
    <div class="card">
        <asp:Label ID="lblError" runat="server" CssClass="error" />
        <asp:Label ID="lblInfo" runat="server" CssClass="mute" />
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id" EmptyDataText="No leads.">
            <Columns>
                <asp:TemplateField>
                    <HeaderTemplate><input type="checkbox" class="all" title="Select all" /></HeaderTemplate>
                    <ItemTemplate><asp:CheckBox ID="chk" runat="server" CssClass="pick" /></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Lead">
                    <ItemTemplate><a href='Lead.aspx?id=<%# Eval("Id") %>'><%#: Eval("Name") %></a></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Phone" HeaderText="Phone" />
                <asp:BoundField DataField="Source" HeaderText="Source" />
                <asp:BoundField DataField="Stage" HeaderText="Stage" />
                <asp:BoundField DataField="WhatsApp" HeaderText="WhatsApp" />
            </Columns>
        </asp:GridView>
    </div>
    <asp:Panel ID="pnlSend" runat="server" CssClass="card" DefaultButton="btnSend">
        <b class="title">Send WhatsApp to selected leads</b><br />
        <asp:TextBox ID="txtTemplate" runat="server" placeholder="Approved template name" MaxLength="200" />
        <asp:TextBox ID="txtLanguage" runat="server" Text="en" MaxLength="20" Width="90" />
        <asp:CheckBox ID="chkName" runat="server" Text="Fill {{1}} in the template with the lead's name" />
        <asp:Button ID="btnSend" runat="server" Text="Send WhatsApp" OnClick="Send"
            OnClientClick="return confirm('Send messages to the selected leads? Each message is charged.');" />
        <p class="mute">Sent only to leads with a valid phone and recorded consent (opt-in), who have not opted out and are not Won.</p>
        <asp:CheckBox ID="chkConsent" runat="server" Text="The selected leads have agreed to receive WhatsApp messages" />
        <asp:Button ID="btnConsent" runat="server" Text="Record opt-in" OnClick="SaveConsent" />
    </asp:Panel>
</asp:Content>
