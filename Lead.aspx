<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Lead.aspx.cs" Inherits="LeadPage" %>
<%@ Register Src="~/ItemRows.ascx" TagPrefix="uc" TagName="ItemRows" %>
<%@ Register Src="~/QuickReply.ascx" TagPrefix="uc" TagName="QuickReply" %>
<%@ Register Src="~/Comms.ascx" TagPrefix="uc" TagName="Comms" %>
<%@ Register Src="~/LeadExtras.ascx" TagPrefix="uc" TagName="LeadExtras" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h2>
    <asp:Label ID="lblError" runat="server" CssClass="error" />

    <div class="card">
    <asp:Panel runat="server" DefaultButton="btnSave">
        <b class="title">Lead details</b><br />
        <asp:TextBox ID="txtName" runat="server" placeholder="Name" MaxLength="200" />
        <asp:TextBox ID="txtPhone" runat="server" placeholder="Phone" MaxLength="50" />
        <asp:TextBox ID="txtEmail" runat="server" placeholder="Email" MaxLength="200" />
        <asp:TextBox ID="txtService" runat="server" placeholder="Service" MaxLength="200" />
        <asp:DropDownList ID="ddlStage" runat="server" />
        <asp:TextBox ID="txtValue" runat="server" placeholder="Value" />
        <asp:DropDownList ID="ddlOwner" runat="server" />
        <asp:CheckBox ID="chkOptIn" runat="server" Text="WhatsApp consent (opt-in)" />
        <asp:CheckBox ID="chkOptOut" runat="server" Text="Do not send messages (opt-out)" />
        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="Save" />
    </asp:Panel>
    </div>

    <div class="card">
        <b class="title">Chat</b> <a href='Lead.aspx?id=<%: Request.QueryString["id"] %>'>Refresh</a>
        <asp:Timer ID="tmr" runat="server" OnTick="AutoRefresh" />
        <asp:UpdatePanel ID="upChat" runat="server">
        <Triggers><asp:AsyncPostBackTrigger ControlID="tmr" EventName="Tick" /></Triggers>
        <ContentTemplate>
        <div class="chat">
            <asp:Repeater ID="rptMessages" runat="server">
                <ItemTemplate>
                    <div class='msg <%# (string)Eval("Direction") == "out" ? "out" : "" %>'><%#: Eval("Body") %><br /><span class="mute"><%#: BasePage.Local(Eval("CreatedAt")) %></span></div>
                </ItemTemplate>
            </asp:Repeater>
        </div>
        <asp:Label ID="lblChat" runat="server" CssClass="mute" />
        </ContentTemplate>
        </asp:UpdatePanel>
        <asp:Panel ID="pnlReply" runat="server" DefaultButton="btnSend">
            <uc:QuickReply runat="server" />
            <asp:TextBox ID="txtReply" runat="server" placeholder="Type a reply" MaxLength="1000" Width="70%" />
            <asp:Button ID="btnSend" runat="server" Text="Send" OnClick="Send" />
        </asp:Panel>
    </div>

    <asp:Panel ID="pnlAi" runat="server" CssClass="card" Visible="false">
        <asp:Literal ID="litAi" runat="server" />
        <asp:Button ID="btnAi" runat="server" Text="Pause AI" OnClick="ToggleAi" CausesValidation="false" />
    </asp:Panel>
    <asp:Panel ID="pnlWa" runat="server" CssClass="card" DefaultButton="btnWa">
        <b class="title">WhatsApp reply</b><br />
        <uc:QuickReply runat="server" />
        <asp:TextBox ID="txtWa" runat="server" placeholder="Reply on WhatsApp" MaxLength="1000" Width="70%" />
        <asp:Button ID="btnWa" runat="server" Text="Send WhatsApp" OnClick="SendWa" />
    </asp:Panel>

    <div class="card">
    <asp:Panel runat="server" DefaultButton="btnFollow">
        <b class="title">Follow-up</b><br />
        <asp:TextBox ID="txtDue" runat="server" TextMode="DateTimeLocal" />
        <asp:TextBox ID="txtTask" runat="server" placeholder="What needs to be done" MaxLength="300" />
        <asp:Button ID="btnFollow" runat="server" Text="Set" OnClick="AddFollowUp" />
        <asp:Repeater ID="rptFollow" runat="server">
            <ItemTemplate><div><%#: Eval("Task") %> <span class="mute"><%#: BasePage.Local(Eval("DueAt")) %> <%# (bool)Eval("Done") ? "(done)" : "(pending)" %></span></div></ItemTemplate>
        </asp:Repeater>
    </asp:Panel>
    </div>

    <div class="card">
    <asp:Panel runat="server" DefaultButton="btnNote">
        <b class="title">Notes</b><br />
        <asp:TextBox ID="txtNote" runat="server" placeholder="Write a note" Width="70%" />
        <asp:Button ID="btnNote" runat="server" Text="Add" OnClick="AddNote" />
        <asp:Repeater ID="rptNotes" runat="server">
            <ItemTemplate><p><%#: Eval("Body") %><br /><span class="mute"><%#: Eval("Author") %> - <%#: BasePage.Local(Eval("CreatedAt")) %></span></p></ItemTemplate>
        </asp:Repeater>
    </asp:Panel>
    </div>

    <div class="card" id="cardQuote" runat="server">
    <asp:Panel runat="server" DefaultButton="btnQuote">
        <b class="title">Create quotation</b><a class="title-link" href='InvoiceNew.aspx?id=<%: Request.QueryString["id"] %>'>Create invoice directly</a>
        <uc:ItemRows ID="items" runat="server" />
        Tax % <asp:TextBox ID="txtTax" runat="server" Text="18" Width="70" />
        <asp:TextBox ID="txtTerms" runat="server" placeholder="Terms" MaxLength="1000" />
        <asp:Button ID="btnQuote" runat="server" Text="Create quotation" OnClick="AddQuote" />
        <asp:Repeater ID="rptQuotes" runat="server">
            <ItemTemplate><div><a href='Quote.aspx?id=<%# Eval("Id") %>'>Q-<%# Eval("Id") %></a> Rs <%#: Eval("Total", "{0:N2}") %> (<%#: Eval("Status") %>)</div></ItemTemplate>
        </asp:Repeater>
    </asp:Panel>
    </div>
    <uc:Comms runat="server" />
    <uc:LeadExtras runat="server" />
</asp:Content>
