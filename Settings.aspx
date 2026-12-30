<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Settings.aspx.cs" Inherits="SettingsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Settings</h2>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <asp:Panel ID="pnlBusiness" runat="server" CssClass="card settings" DefaultButton="btnSave">
        <b class="title">Business and invoice</b>
        <label>Business name <asp:TextBox ID="txtBusiness" runat="server" MaxLength="200" /></label>
        <label>Address <asp:TextBox ID="txtAddress" runat="server" MaxLength="500" /></label>
        <label>Phone <asp:TextBox ID="txtPhone" runat="server" MaxLength="50" /></label>
        <label>Email <asp:TextBox ID="txtEmail" runat="server" MaxLength="200" /></label>
        <label>GSTIN <asp:TextBox ID="txtGstin" runat="server" MaxLength="20" /></label>
        <label>Invoice number prefix <asp:TextBox ID="txtPrefix" runat="server" MaxLength="20" /></label>
        <label>Default Tax % <asp:TextBox ID="txtTax" runat="server" /></label>
        <label>Default terms <asp:TextBox ID="txtTerms" runat="server" MaxLength="1000" /></label>
        <label>Bank / UPI details <asp:TextBox ID="txtBank" runat="server" TextMode="MultiLine" Rows="3" MaxLength="1000" /></label>
        <label>Auto refresh (seconds, 0 = off) <asp:TextBox ID="txtRefresh" runat="server" TextMode="Number" /></label>
        <label><asp:CheckBox ID="chkNotifyEmail" runat="server" /> Also email members about new leads, assigned leads and due follow-ups (needs SMTP in Web.config)</label>
        <asp:Button ID="btnSave" runat="server" Text="Save settings" OnClick="Save" />
    </asp:Panel>
    <asp:Panel ID="pnlConnect" runat="server" CssClass="card settings">
        <b class="title">Option 1: Connect with Facebook (recommended)</b>
        <p class="mute">Sign in with Facebook, choose your Page, and the CRM saves the token and starts receiving your Facebook and linked Instagram enquiries. You must be an admin of the Page.</p>
        <p><asp:Literal ID="litConnected" runat="server" /></p>
        <asp:Button ID="btnConnect" runat="server" Text="Connect with Facebook" OnClick="ConnectFacebook" CausesValidation="false" />
        <asp:Button ID="btnCheck" runat="server" Text="Check connection" OnClick="CheckConnection" CausesValidation="false" />
        <asp:Button ID="btnDisconnect" runat="server" Text="Disconnect" OnClick="Disconnect" CausesValidation="false" OnClientClick="return confirm('Disconnect Facebook and Instagram? New enquiries will stop arriving.');" />
        <asp:Label ID="lblConnect" runat="server" CssClass="error" />
    </asp:Panel>
    <asp:Panel ID="pnlEvents" runat="server" CssClass="card settings">
        <b class="title">Recent events from Facebook / Instagram / WhatsApp</b>
        <p class="mute">The last events Meta sent to this company. If you send a test message and nothing appears here, the webhook is not reaching the CRM.</p>
        <asp:Literal ID="litEvents" runat="server" />
    </asp:Panel>
    <asp:Panel ID="pnlSources" runat="server" CssClass="card settings">
        <b class="title">Lead sources: IndiaMART, JustDial and other portals</b>
        <p class="mute">Paste the address of each portal into that portal's lead / CRM integration settings. Every enquiry it sends becomes a new lead of this company, with the portal as its source. Keep these addresses private: anyone who has one can add leads.</p>
        <asp:Literal ID="litSources" runat="server" />
        <p>
            <asp:DropDownList ID="ddlSrcReset" runat="server" />
            <asp:Button ID="btnSrcReset" runat="server" Text="Create a new address" OnClick="ResetSource" CausesValidation="false"
                OnClientClick="return confirm('The old address will stop working. Continue?');" />
        </p>
        <p class="mute"><b>IndiaMART:</b> Lead Manager &gt; Import/Export Leads &gt; Push API (paid add-on) &gt; choose Other and paste the address. <b>JustDial:</b> ask your JustDial account manager to send leads to the address (it works with GET or POST). Other portals: use their "webhook" or "API" lead setting.</p>
        <hr />
        <b>IndiaMART Pull (fallback, every 10-15 minutes)</b>
        <p class="mute">Also brings in enquiries from before the Push API was switched on. Get the key in Lead Manager &gt; Import/Export Leads &gt; Pull API.</p>
        <asp:TextBox ID="txtImKey" runat="server" placeholder="Pull API key" autocomplete="off" />
        <asp:Button ID="btnImSave" runat="server" Text="Save key" OnClick="SaveImKey" CausesValidation="false" />
        <asp:Button ID="btnImPull" runat="server" Text="Fetch now" OnClick="PullNow" CausesValidation="false" />
        <asp:Button ID="btnImRemove" runat="server" Text="Remove key" OnClick="RemoveImKey" CausesValidation="false" />
        <p><asp:Literal ID="litImStatus" runat="server" /></p>
        <asp:Label ID="lblSources" runat="server" CssClass="error" />
    </asp:Panel>
    <asp:Panel ID="pnlOwn" runat="server" CssClass="card settings" DefaultButton="btnOwn">
        <b class="title">Option 2: Use your own Meta app</b>
        <p class="mute">If you have your own Meta developer app, point its webhook at the address below and enter its secret here. Then enter your Page / Instagram / WhatsApp tokens in Option 3. Events are signed with your own secret and go only to your company.</p>
        <p>Webhook callback URL: <b><asp:Literal ID="litOwnUrl" runat="server" /></b><br />
           Verify token: <b><asp:Literal ID="litOwnVerify" runat="server" /></b></p>
        <label>App secret <asp:TextBox ID="txtOwnSecret" runat="server" TextMode="Password" autocomplete="new-password" /> <span class="mute"><asp:Literal ID="litOwnSecretSaved" runat="server" /></span></label>
        <label>Instagram app secret (only if different) <asp:TextBox ID="txtOwnIgSecret" runat="server" TextMode="Password" autocomplete="new-password" /> <span class="mute"><asp:Literal ID="litOwnIgSaved" runat="server" /></span></label>
        <asp:Button ID="btnOwn" runat="server" Text="Save own app" OnClick="SaveOwn" />
        <asp:Button ID="btnNewVerify" runat="server" Text="Generate new verify token" OnClick="NewVerify" CausesValidation="false" />
        <asp:Label ID="lblOwn" runat="server" CssClass="error" />
    </asp:Panel>
    <asp:Panel ID="pnlIntegrations" runat="server" CssClass="card settings" DefaultButton="btnIntegrations">
        <b class="title">Option 3: Enter IDs and tokens by hand</b>
        <p class="mute">Enquiries are matched to your company by these IDs. Leave a token box empty to keep the saved token.
            <asp:Literal ID="litCallback" runat="server" /></p>
        <label>Facebook Page ID <asp:TextBox ID="txtFbId" runat="server" MaxLength="100" /></label>
        <label>Facebook Page access token <asp:TextBox ID="txtFbToken" runat="server" TextMode="Password" autocomplete="new-password" /> <span class="mute"><asp:Literal ID="litFbSaved" runat="server" /></span></label>
        <label>Instagram account ID <asp:TextBox ID="txtIgId" runat="server" MaxLength="100" /></label>
        <label>Instagram token <asp:TextBox ID="txtIgToken" runat="server" TextMode="Password" autocomplete="new-password" /> <span class="mute"><asp:Literal ID="litIgSaved" runat="server" /></span></label>
        <label>WhatsApp phone number ID <asp:TextBox ID="txtWaId" runat="server" MaxLength="100" /></label>
        <label>WhatsApp token <asp:TextBox ID="txtWaToken" runat="server" TextMode="Password" autocomplete="new-password" /> <span class="mute"><asp:Literal ID="litWaSaved" runat="server" /></span></label>
        <asp:Button ID="btnIntegrations" runat="server" Text="Save integrations" OnClick="SaveIntegrations" />
        <asp:Label ID="lblIntegrations" runat="server" CssClass="error" />
    </asp:Panel>
    <asp:Panel runat="server" CssClass="card settings" DefaultButton="btnPassword">
        <b class="title">Change your password</b>
        <label>Current password <asp:TextBox ID="txtOld" runat="server" TextMode="Password" /></label>
        <label>New password (8+) <asp:TextBox ID="txtNew" runat="server" TextMode="Password" autocomplete="new-password" /></label>
        <asp:Button ID="btnPassword" runat="server" Text="Change password" OnClick="ChangePassword" />
    </asp:Panel>
</asp:Content>
