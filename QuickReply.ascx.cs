using System;
using System.Web.UI;

public partial class QuickReplyControl : UserControl
{
    protected void Page_Load(object sender, EventArgs e)
    {
        rpt.DataSource = Db.Query("SELECT Title,Body FROM QuickReplies ORDER BY Title");
        rpt.DataBind();
    }
}
