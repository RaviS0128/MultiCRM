<%@ Control Language="C#" CodeFile="QuickReply.ascx.cs" Inherits="QuickReplyControl" %>
<select class="quick" aria-label="Quick reply">
    <option value="">-- quick reply --</option>
    <asp:Repeater ID="rpt" runat="server">
        <ItemTemplate><option value='<%#: Eval("Body") %>'><%#: Eval("Title") %></option></ItemTemplate>
    </asp:Repeater>
</select>
