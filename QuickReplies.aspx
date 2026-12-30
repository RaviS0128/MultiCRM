<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="QuickReplies.aspx.cs" Inherits="QuickRepliesPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Quick replies</h2>
    <asp:Panel ID="pnlAdd" runat="server" CssClass="card" DefaultButton="btnAdd">
        <asp:TextBox ID="txtTitle" runat="server" placeholder="Title, e.g. Price list" MaxLength="100" />
        <asp:TextBox ID="txtBody" runat="server" placeholder="Message" MaxLength="1000" Width="60%" />
        <asp:Button ID="btnAdd" runat="server" Text="Add" OnClick="Add" />
    </asp:Panel>
    <div class="card">
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id"
            OnRowCommand="Remove" EmptyDataText="No quick replies yet.">
            <Columns>
                <asp:BoundField DataField="Title" HeaderText="Name" />
                <asp:BoundField DataField="Body" HeaderText="Message" />
                <asp:ButtonField CommandName="remove" Text="Remove" />
            </Columns>
        </asp:GridView>
    </div>
</asp:Content>
