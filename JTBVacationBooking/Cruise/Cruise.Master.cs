using System;
using System.Web.UI.WebControls;

namespace JTBVacationBooking.Cruise
{
    public partial class CruiseMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string path = Request.Url != null ? Request.Url.AbsolutePath : string.Empty;

            MarkCurrent(NavDashboard, path.EndsWith("/Cruise/Default.aspx", StringComparison.OrdinalIgnoreCase) || path.EndsWith("/Cruise/", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavCruises, path.EndsWith("/Cruise/Cruises.aspx", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavRooms, path.EndsWith("/Cruise/Rooms.aspx", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavBookings, path.EndsWith("/Cruise/Bookings.aspx", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavTestServices, path.EndsWith("/Cruise/TestServices.aspx", StringComparison.OrdinalIgnoreCase));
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
