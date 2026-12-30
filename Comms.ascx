<%@ Control Language="C#" CodeFile="Comms.ascx.cs" Inherits="Comms" %>
<asp:Panel runat="server" CssClass="card" DefaultButton="btnEmail">
    <b class="title">Email</b> <span class="mute"><asp:Literal ID="litEmail" runat="server" Mode="Encode" /></span><br />
    <asp:TextBox ID="txtSubject" runat="server" placeholder="Subject" MaxLength="200" Width="60%" /><br />
    <asp:TextBox ID="txtBody" runat="server" TextMode="MultiLine" Rows="4" Width="80%" MaxLength="4000" />
    <asp:Button ID="btnEmail" runat="server" Text="Send email" OnClick="SendEmail" />
</asp:Panel>
<div class="card">
    <b class="title">SMS</b> <span class="mute">Approved (DLT) templates only. {name} in the message is replaced with the lead's name.</span><br />
    <asp:DropDownList ID="ddlSms" runat="server" />
    <asp:Button ID="btnSms" runat="server" Text="Send SMS" OnClick="SendSms" />
</div>
<div class="card">
    <asp:Label ID="lblError" runat="server" CssClass="error" />
    <b class="title">Email / SMS record</b><a class="title-link" href='Tickets.aspx?lead=<%: Request.QueryString["id"] %>'>Create support ticket</a>
    <asp:Repeater ID="rpt" runat="server">
        <ItemTemplate><div><%#: Eval("Channel") %> - <%#: Eval("Target") %> - <%#: Eval("Status") %> <span class="mute"><%#: BasePage.Local(Eval("CreatedAt")) %> <%#: Eval("Detail") %></span></div></ItemTemplate>
    </asp:Repeater>
</div>
