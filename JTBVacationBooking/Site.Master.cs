using System;
using System.Web.UI.WebControls;

namespace JTBVacationBooking
{
    public partial class SiteMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            bool loggedIn = Session["UserId"] != null;
            LoggedOutNav.Visible = !loggedIn;
            LoggedInNav.Visible = loggedIn;

            if (loggedIn)
            {
                string name = Convert.ToString(Session["FullName"]);
                WelcomeLabel.Text = "Hi, " + Server.HtmlEncode(name);
            }

            string path = Request.Url != null ? Request.Url.AbsolutePath : string.Empty;
            MarkCurrent(NavSearch, path.EndsWith("/Default.aspx", StringComparison.OrdinalIgnoreCase) || path.Equals("/", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavLogin, path.EndsWith("/Login.aspx", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavRegister, path.EndsWith("/Register.aspx", StringComparison.OrdinalIgnoreCase));
        }

        private static void MarkCurrent(HyperLink link, bool isCurrent)
        {
            if (link == null) return;
            if (isCurrent)
            {
                link.Attributes["aria-current"] = "page";
            }
            else
            {
                link.Attributes.Remove("aria-current");
            }
        }
    }
}
