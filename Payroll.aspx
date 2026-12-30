<%@ Page Language="C#" MasterPageFile="~/Site.master" CodeFile="Payroll.aspx.cs" Inherits="PayrollPage" %>
<asp:Content ContentPlaceHolderID="Body" runat="server">
    <h2>Payroll</h2>
    <asp:Label ID="lblMessage" runat="server" CssClass="error" />
    <asp:Panel ID="pnlStructure" runat="server" CssClass="card settings">
        <b class="title">Salary structure</b>
        <asp:DropDownList ID="ddlUser" runat="server" AutoPostBack="true" OnSelectedIndexChanged="PickUser" />
        <label>Designation <asp:TextBox ID="txtDesignation" runat="server" MaxLength="100" /></label>
        <label>Joining date <asp:TextBox ID="txtJoin" runat="server" TextMode="Date" /></label>
        <label>Basic (per month) <asp:TextBox ID="txtBasic" runat="server" /></label>
        <label>House rent allowance <asp:TextBox ID="txtHra" runat="server" /></label>
        <label>Other allowance <asp:TextBox ID="txtOther" runat="server" /></label>
        <label>PF % of basic <asp:TextBox ID="txtPf" runat="server" /></label>
        <label>Professional tax (fixed) <asp:TextBox ID="txtPt" runat="server" /></label>
        <label>Other deduction (fixed) <asp:TextBox ID="txtOd" runat="server" /></label>
        <label>Bank account <asp:TextBox ID="txtBank" runat="server" MaxLength="100" /></label>
        <asp:Button ID="btnSaveStructure" runat="server" Text="Save" OnClick="SaveStructure" />
    </asp:Panel>
    <div class="card">
        <asp:Panel ID="pnlRun" runat="server" DefaultButton="btnShow">
            <b class="title">Payslips</b>
            <asp:TextBox ID="txtMonth" runat="server" TextMode="Month" />
            <asp:Button ID="btnShow" runat="server" Text="Show" OnClick="Show" />
            <asp:Button ID="btnGenerate" runat="server" Text="Calculate payroll for this month" OnClick="Generate" />
            <asp:Button ID="btnPaidAll" runat="server" Text="Mark all as paid" OnClick="PaidAll" OnClientClick="return confirm('Mark every payslip of this month as paid? Paid payslips can no longer be recalculated.');" />
        </asp:Panel>
        <p class="mute"><asp:Literal ID="litNote" runat="server" /></p>
        <asp:GridView ID="gv" runat="server" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id" OnRowCommand="RowCommand" EmptyDataText="No payslips for this month.">
            <Columns>
                <asp:BoundField DataField="Name" HeaderText="Employee" />
                <asp:BoundField DataField="AbsentDays" HeaderText="Unpaid days" DataFormatString="{0:0.#}" />
                <asp:BoundField DataField="Gross" HeaderText="Gross" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Deductions" HeaderText="Deductions" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Net" HeaderText="Net pay" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Status" HeaderText="Status" />
                <asp:TemplateField>
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CommandName="pdf" CommandArgument="<%# Container.DataItemIndex %>" Text="Payslip PDF" CausesValidation="false" />
                        <asp:LinkButton runat="server" CommandName="paid" CommandArgument="<%# Container.DataItemIndex %>" Text="Mark paid" CausesValidation="false"
                            Visible='<%# (string)Eval("Status") == "Draft" && Can("payroll") %>' />
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
        <p><b><asp:Literal ID="litTotal" runat="server" /></b></p>
    </div>
</asp:Content>
