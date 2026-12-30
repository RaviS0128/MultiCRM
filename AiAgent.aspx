<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="AiAgent.aspx.cs" Inherits="AiAgentPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>AI agent</h2>
    <p class="mute">The AI answers customers who write to your Messenger, Instagram or WhatsApp, using only the information below, your services and your products. When it is unsure, or the customer wants a person, it stops, tells the lead's owner and leaves the chat to your team. It also stays quiet for 30 minutes after a team member replies. Customer messages are sent to Anthropic's Claude API to produce the answer, and the API charges per use.</p>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <asp:Panel ID="pnlMain" runat="server" CssClass="card settings">
        <label><asp:CheckBox ID="chkOn" runat="server" /> AI agent is on</label>
        <b class="title">Channels</b>
        <asp:CheckBoxList ID="cblSources" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" />
        <label>Claude API key <asp:TextBox ID="txtKey" runat="server" TextMode="Password" autocomplete="off" placeholder="Leave empty to keep the saved key" /></label>
        <p class="mute"><asp:Literal ID="litKey" runat="server" /></p>
        <label>Model (leave empty for the default) <asp:TextBox ID="txtModel" runat="server" MaxLength="60" /></label>
        <label>What the AI should know about your business (opening hours, delivery, policies, offers, frequently asked questions)
            <asp:TextBox ID="txtKnowledge" runat="server" TextMode="MultiLine" Rows="12" MaxLength="6000" /></label>
        <label>Message sent when the AI hands over (optional) <asp:TextBox ID="txtHandover" runat="server" MaxLength="300" Text="Thank you. Our team will reply to you shortly." /></label>
        <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="Save" />
    </asp:Panel>
    <asp:Panel ID="pnlTest" runat="server" CssClass="card" DefaultButton="btnTest">
        <b class="title">Test (nothing is sent to anyone)</b>
        <asp:TextBox ID="txtTest" runat="server" placeholder="Type a customer message, for example: What are your charges?" MaxLength="500" Width="70%" />
        <asp:Button ID="btnTest" runat="server" Text="Ask" OnClick="Test" />
        <p><asp:Literal ID="litReply" runat="server" /></p>
    </asp:Panel>
</asp:Content>
