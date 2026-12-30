<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="AutoReply.aspx.cs" Inherits="AutoReplyPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Auto reply to new leads</h2>
    <p class="mute">When a new lead arrives, the CRM can reply at once. This happens only for a brand-new lead, once. Use {name}, {company} and {phone} in the texts.</p>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <asp:Panel ID="pnlMain" runat="server" CssClass="card settings">
        <b class="title">Which leads</b>
        <asp:CheckBoxList ID="cblSources" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" />

        <b class="title">Email</b>
        <label><asp:CheckBox ID="chkEmail" runat="server" /> Send an email (only when the lead has an email address; uses the platform SMTP settings)</label>
        <label>Subject <asp:TextBox ID="txtSubject" runat="server" MaxLength="200" /></label>
        <label>Message <asp:TextBox ID="txtEmailBody" runat="server" TextMode="MultiLine" Rows="5" MaxLength="2000" /></label>
        <label>Message outside working hours (optional) <asp:TextBox ID="txtEmailOff" runat="server" TextMode="MultiLine" Rows="3" MaxLength="2000" /></label>

        <b class="title">Chat reply (Messenger, Instagram, WhatsApp)</b>
        <label><asp:CheckBox ID="chkChat" runat="server" /> Reply in the same chat when the person writes to you (free text is allowed because they just messaged you)</label>
        <label>Message <asp:TextBox ID="txtChat" runat="server" TextMode="MultiLine" Rows="3" MaxLength="1000" /></label>
        <label>Message outside working hours (optional) <asp:TextBox ID="txtChatOff" runat="server" TextMode="MultiLine" Rows="3" MaxLength="1000" /></label>

        <b class="title">WhatsApp template (portal and lead-ad leads)</b>
        <p class="mute">These people have not messaged your WhatsApp number, so WhatsApp only allows a template that Meta has approved. Create it in your WhatsApp Business account and enter its exact name here. Meta may charge for template messages.</p>
        <label><asp:CheckBox ID="chkTpl" runat="server" /> Send the template to the lead's phone number</label>
        <label>Template name <asp:TextBox ID="txtTpl" runat="server" MaxLength="100" /></label>
        <label>Language code (for example en, en_US, hi) <asp:TextBox ID="txtLang" runat="server" MaxLength="10" /></label>
        <label><asp:CheckBox ID="chkTplName" runat="server" /> The template has one variable {{1}} that should receive the lead's name</label>

        <b class="title">Working hours</b>
        <label><asp:CheckBox ID="chkHours" runat="server" /> Use the "outside working hours" texts when a lead arrives outside these hours</label>
        <label>From <asp:TextBox ID="txtStart" runat="server" TextMode="Time" /></label>
        <label>To <asp:TextBox ID="txtEnd" runat="server" TextMode="Time" /></label>
        <label>Time zone, minutes ahead of UTC (India = 330) <asp:TextBox ID="txtOffset" runat="server" TextMode="Number" /></label>

        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="Save" />
    </asp:Panel>
    <div class="card">
        <b class="title">Latest automatic replies</b>
        <asp:Literal ID="litLog" runat="server" />
    </div>
</asp:Content>
