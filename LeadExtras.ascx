<%@ Control Language="C#" CodeFile="LeadExtras.ascx.cs" Inherits="LeadExtras" %>
<asp:Label ID="lblDuplicate" runat="server" CssClass="card error" Visible="false" />
<asp:Panel runat="server" CssClass="card" DefaultButton="btnSave">
    <b class="title">Priority, tags and lost reason</b><br />
    <asp:DropDownList ID="ddlPriority" runat="server">
        <asp:ListItem>Hot</asp:ListItem><asp:ListItem>Normal</asp:ListItem><asp:ListItem>Cold</asp:ListItem>
    </asp:DropDownList>
    <asp:TextBox ID="txtTags" runat="server" placeholder="Tags (comma separated)" MaxLength="200" />
    <asp:TextBox ID="txtLost" runat="server" placeholder="Reason for losing" MaxLength="200" Width="40%" />
    <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="Save" />
</asp:Panel>
<div class="card">
    <b class="title">Files</b> <span class="mute">PDF, JPG, PNG, DOCX, XLSX; up to 5 MB</span><br />
    <asp:FileUpload ID="fu" runat="server" />
    <asp:Button ID="btnUpload" runat="server" Text="Upload" OnClick="Upload" />
    <asp:Label ID="lblError" runat="server" CssClass="error" />
    <asp:Repeater ID="rptFiles" runat="server">
        <ItemTemplate><div><a href='Files.aspx?id=<%# Eval("Id") %>'><%#: Eval("FileName") %></a> <span class="mute"><%#: BasePage.Local(Eval("CreatedAt")) %></span></div></ItemTemplate>
    </asp:Repeater>
</div>
<div class="card">
    <b class="title">History</b>
    <asp:Repeater ID="rptHistory" runat="server">
        <ItemTemplate><div><%#: Eval("Detail") %> <span class="mute"><%#: BasePage.Local(Eval("CreatedAt")) %></span></div></ItemTemplate>
    </asp:Repeater>
</div>
