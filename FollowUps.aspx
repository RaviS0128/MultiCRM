<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="FollowUps.aspx.cs" Inherits="FollowUpsPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Pending follow-ups</h2>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id"
            OnRowCommand="Done" EmptyDataText="No pending follow-ups.">
            <Columns>
                <asp:TemplateField HeaderText="When">
                    <ItemTemplate><%#: BasePage.Local(Eval("DueAt")) %> <%# (DateTime)Eval("DueAt") < DateTime.UtcNow ? "<b class='error'>Overdue</b>" : "" %></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Lead">
                    <ItemTemplate><a href='Lead.aspx?id=<%# Eval("LeadId") %>'><%#: Eval("Name") %></a></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Task" HeaderText="Task" />
                <asp:ButtonField CommandName="done" Text="Done" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
