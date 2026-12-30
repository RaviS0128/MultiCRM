<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Pipeline.aspx.cs" Inherits="PipelinePage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Pipeline</h2>
    <p class="mute">Each column shows the 50 latest leads. Use the arrows to change the stage.</p>
    <div class="board">
        <asp:Repeater ID="rptStages" runat="server" OnItemDataBound="BindColumn">
            <ItemTemplate>
                <div class="col">
                    <b><%#: Container.DataItem %></b>
                    <asp:Repeater ID="rptLeads" runat="server">
                        <ItemTemplate>
                            <div class="card">
                                <a href='Lead.aspx?id=<%# Eval("Id") %>'><%#: Eval("Name") %></a>
                                <div class="mute"><%#: Eval("Source") %> | <%#: Eval("Priority") %> | <%#: Eval("Owner") %></div>
                                <asp:LinkButton runat="server" CommandName="back" CommandArgument='<%# Eval("Id") %>' OnCommand="Move">&#9664; Back</asp:LinkButton>
                                &nbsp;
                                <asp:LinkButton runat="server" CommandName="next" CommandArgument='<%# Eval("Id") %>' OnCommand="Move">Next &#9654;</asp:LinkButton>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
            </ItemTemplate>
        </asp:Repeater>
    </div>
</asp:Content>
