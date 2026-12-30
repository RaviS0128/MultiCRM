using System;
using System.Web.UI.WebControls;

public partial class FollowUpsPage : BasePage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    void Bind()
    {
        gv.DataSource = Db.Query(@"SELECT f.*, l.Name FROM FollowUps f JOIN Leads l ON l.Id=f.LeadId
            WHERE f.Done=0 AND (@a=1 OR l.OwnerId=@u) ORDER BY f.DueAt", "@a", SeeAll, "@u", UserId);
        gv.DataBind();
    }

    protected void Done(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "done") return;
        var id = (int)gv.DataKeys[Convert.ToInt32(e.CommandArgument)].Value;
        Db.Execute(@"UPDATE f SET Done=1 FROM FollowUps f JOIN Leads l ON l.Id=f.LeadId
            WHERE f.Id=@i AND (@a=1 OR l.OwnerId=@u)", "@i", id, "@a", SeeAll, "@u", UserId);
        Bind();
    }
}
