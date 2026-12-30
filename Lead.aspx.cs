using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

public partial class LeadPage : BasePage
{
    DataRow lead;

    protected void Page_Load(object sender, EventArgs e)
    {
        lead = LoadLead(QueryId); // permission check on every request
        var seconds = CrmSettings.RefreshSeconds;
        tmr.Enabled = seconds > 0 && (CanChat() || (string)lead["Phone"] != "");
        if (seconds > 0) tmr.Interval = seconds * 1000;
        if (IsPostBack) return;

        var id = (int)lead["Id"];
        litTitle.Text = lead["Name"] + " (" + lead["Source"] + ")";
        txtName.Text = (string)lead["Name"];
        chkOptIn.Checked = (bool)lead["WaOptIn"];
        chkOptOut.Checked = (bool)lead["WaOptOut"];
        txtPhone.Text = (string)lead["Phone"];
        txtEmail.Text = (string)lead["Email"];
        txtService.Text = (string)lead["Service"];
        txtValue.Text = ((decimal)lead["Value"]).ToString("0.##", CultureInfo.InvariantCulture);
        foreach (var s in LeadService.Stages) ddlStage.Items.Add(s);
        ddlStage.SelectedValue = (string)lead["Stage"];

        cardQuote.Visible = Can("billing");
        ddlOwner.Visible = IsAdmin;
        if (IsAdmin)
        {
            ddlOwner.Items.Add(new ListItem("Unassigned", ""));
            foreach (DataRow u in Db.Query("SELECT Id,Name FROM Users WHERE Active=1 OR Id=@o", "@o", lead["OwnerId"]).Rows)
                ddlOwner.Items.Add(new ListItem((string)u["Name"], u["Id"].ToString()));
            ddlOwner.SelectedValue = Convert.ToString(lead["OwnerId"]);
        }

        BindChat();
        rptFollow.DataSource = Db.Query("SELECT * FROM FollowUps WHERE LeadId=@i ORDER BY Done, DueAt", "@i", id);
        rptNotes.DataSource = Db.Query(@"SELECT n.*, u.Name AS Author FROM Notes n LEFT JOIN Users u ON u.Id=n.UserId
            WHERE LeadId=@i ORDER BY n.Id DESC", "@i", id);
        rptQuotes.DataSource = Db.Query("SELECT * FROM Quotes WHERE LeadId=@i ORDER BY Id DESC", "@i", id);
        rptFollow.DataBind();
        rptNotes.DataBind();
        rptQuotes.DataBind();

        pnlReply.Visible = CanChat();
        pnlWa.Visible = WaWindowOpen();
        var aiSource = (string)lead["Source"];
        pnlAi.Visible = CrmSettings.Get("AiOn", "0") == "1" && Array.IndexOf(AiAgent.Sources, aiSource) >= 0;
        if (pnlAi.Visible)
        {
            bool paused = (bool)lead["AiPaused"];
            litAi.Text = paused ? "AI agent is <b>paused</b> for this lead (handed over or switched off)." : "AI agent is <b>answering</b> this lead.";
            btnAi.Text = paused ? "Resume AI" : "Pause AI";
        }
    }

    void BindChat()
    {
        Db.Execute("UPDATE Leads SET Unread=0 WHERE Id=@i", "@i", lead["Id"]);
        rptMessages.DataSource = Db.Query("SELECT * FROM Messages WHERE LeadId=@i ORDER BY Id", "@i", lead["Id"]);
        rptMessages.DataBind();
        if (!CanChat()) lblChat.Text = WaWindowOpen() ? "" : "Chat reply is not available for this source. Contact by phone or email.";
        else lblChat.Text = WindowOpen() ? "" : "The 24-hour window is closed. Wait for the customer's next message.";
    }

    protected void AutoRefresh(object sender, EventArgs e) { BindChat(); }

    bool CanChat()
    {
        var s = (string)lead["Source"];
        return s == "facebook" || s == "instagram";
    }

    bool WindowOpen()
    {
        return lead["LastInbound"] != DBNull.Value && DateTime.UtcNow - (DateTime)lead["LastInbound"] < TimeSpan.FromHours(24);
    }

    // Free text only if the customer sent a WhatsApp message in the last 24 hours
    bool WaWindowOpen()
    {
        return lead["WaLastInbound"] != DBNull.Value && DateTime.UtcNow - (DateTime)lead["WaLastInbound"] < TimeSpan.FromHours(24);
    }

    protected void SendWa(object sender, EventArgs e)
    {
        var text = txtWa.Text.Trim();
        var phone = WhatsApp.Normalize((string)lead["Phone"]);
        if (text.Length == 0 || phone == null || !WaWindowOpen()) { lblError.Text = "The WhatsApp message cannot be sent."; return; }
        try { Meta.SendWhatsAppText(phone, text); }
        catch (InvalidOperationException ex) { lblError.Text = ex.Message; return; }
        Db.Execute("INSERT INTO Messages(LeadId,Direction,Body) VALUES(@l,'out',@b)", "@l", lead["Id"],
            "@b", "[WhatsApp] " + text + (Meta.DemoMode ? " (demo)" : ""));
        Reload();
    }

    protected void ToggleAi(object sender, EventArgs e)
    {
        Db.Execute("UPDATE Leads SET AiPaused = 1 - AiPaused WHERE Id=@i", "@i", lead["Id"]);
        Reload();
    }

    void Reload() { Response.Redirect("Lead.aspx?id=" + lead["Id"]); }

    protected void Save(object sender, EventArgs e)
    {
        decimal value;
        if (txtName.Text.Trim().Length == 0 || !TryNumber(txtValue.Text, out value))
        {
            lblError.Text = "Enter a name and a valid value.";
            return;
        }
        // Only an admin can change the owner
        object owner = lead["OwnerId"];
        if (IsAdmin) owner = ddlOwner.SelectedValue.Length == 0 ? (object)DBNull.Value : int.Parse(ddlOwner.SelectedValue);
        Db.Execute(@"UPDATE Leads SET Name=@n,Phone=@p,Email=@e,Service=@s,Stage=@st,Value=@v,OwnerId=@o,WaOptIn=@wi,WaOptOut=@wo,
            UpdatedAt=SYSUTCDATETIME() WHERE Id=@i",
            "@n", txtName.Text.Trim(), "@p", txtPhone.Text.Trim(), "@e", txtEmail.Text.Trim(), "@s", txtService.Text.Trim(),
            "@st", ddlStage.SelectedValue, "@v", value, "@o", owner, "@wi", chkOptIn.Checked, "@wo", chkOptOut.Checked, "@i", lead["Id"]);
        var leadId = (int)lead["Id"];
        if ((string)lead["Stage"] != ddlStage.SelectedValue)
            Audit.Log(this, "stage", "lead", leadId, txtName.Text.Trim() + ": " + lead["Stage"] + " -> " + ddlStage.SelectedValue);
        if (Convert.ToString(lead["OwnerId"]) != Convert.ToString(owner))
        {
            Audit.Log(this, "owner", "lead", leadId, txtName.Text.Trim() + " reassigned");
            if (owner != DBNull.Value && (int)owner != UserId)
                Notifier.Add((int)owner, "assigned", "Lead assigned to you: " + txtName.Text.Trim(), "Lead.aspx?id=" + leadId);
        }
        Reload();
    }

    protected void Send(object sender, EventArgs e)
    {
        var text = txtReply.Text.Trim();
        if (text.Length == 0 || !CanChat() || !WindowOpen()) { lblError.Text = "The message cannot be sent."; return; }
        string mid;
        try { mid = Meta.Send((string)lead["Source"], (string)lead["ExternalId"], text); }
        catch (InvalidOperationException ex) { lblError.Text = ex.Message; return; }
        if (mid == "") mid = null;
        // Do not insert again if the echo webhook arrived first
        try
        {
            Db.Execute(@"IF @m IS NULL OR NOT EXISTS(SELECT 1 FROM Messages WHERE Mid=@m)
                INSERT INTO Messages(LeadId,Direction,Body,Mid) VALUES(@l,'out',@b,@m)",
                "@m", mid, "@l", lead["Id"], "@b", Meta.DemoMode ? text + " (demo)" : text);
        }
        catch (SqlException ex)
        {
            if (ex.Number != 2601 && ex.Number != 2627) throw;
        }
        Db.Execute(@"UPDATE Leads SET Stage=CASE WHEN Stage='New' THEN 'Contacted' ELSE Stage END,
            UpdatedAt=SYSUTCDATETIME() WHERE Id=@i", "@i", lead["Id"]);
        Reload();
    }

    protected void AddFollowUp(object sender, EventArgs e)
    {
        DateTime due;
        if (!TryUtc(txtDue.Text, out due) || txtTask.Text.Trim().Length == 0) { lblError.Text = "Enter the date/time and the task."; return; }
        Db.Execute("INSERT INTO FollowUps(LeadId,DueAt,Task) VALUES(@l,@d,@t)", "@l", lead["Id"], "@d", due, "@t", txtTask.Text.Trim());
        Reload();
    }

    protected void AddNote(object sender, EventArgs e)
    {
        if (txtNote.Text.Trim().Length == 0) return;
        Db.Execute("INSERT INTO Notes(LeadId,UserId,Body) VALUES(@l,@u,@b)", "@l", lead["Id"], "@u", UserId, "@b", txtNote.Text.Trim());
        Reload();
    }

    protected void AddQuote(object sender, EventArgs e)
    {
        RequirePermission("billing");
        var lines = items.Read();
        decimal tax;
        if (lines == null || !TryNumber(txtTax.Text, out tax) || tax > 100) { lblError.Text = "Enter items and a valid Tax %."; return; }

        var sub = lines.Sum(i => i.Amount);
        int quoteId;
        using (var c = Db.Open())
        using (var t = c.BeginTransaction())
        {
            using (var cmd = Db.Command(c, t, @"INSERT INTO Quotes(LeadId,TaxPercent,SubTotal,Total,Terms) VALUES(@l,@x,@s,@t,@m);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                "@l", lead["Id"], "@x", tax, "@s", sub, "@t", Math.Round(sub * (1 + tax / 100), 2), "@m", txtTerms.Text.Trim()))
                quoteId = Convert.ToInt32(cmd.ExecuteScalar());
            foreach (var i in lines)
                using (var cmd = Db.Command(c, t, "INSERT INTO QuoteItems(QuoteId,Description,Qty,Rate,Amount) VALUES(@q,@d,@n,@r,@a)",
                    "@q", quoteId, "@d", i.Description, "@n", i.Qty, "@r", i.Rate, "@a", i.Amount))
                    cmd.ExecuteNonQuery();
            t.Commit();
        }
        Audit.Log(this, "create", "quote", quoteId, "Quotation Q-" + quoteId + " for " + lead["Name"]);
        Response.Redirect("Quote.aspx?id=" + quoteId);
    }
}
