using System;
using System.Web.UI.WebControls;

namespace JTBVacationBooking.Airline
{
    public partial class AirlineMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string path = Request.Url != null ? Request.Url.AbsolutePath : string.Empty;

            MarkCurrent(NavDashboard, path.EndsWith("/Airline/Default.aspx", StringComparison.OrdinalIgnoreCase) || path.EndsWith("/Airline/", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavAirplanes, path.EndsWith("/Airline/Airplanes.aspx", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavFlights, path.EndsWith("/Airline/Flights.aspx", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavBookings, path.EndsWith("/Airline/Bookings.aspx", StringComparison.OrdinalIgnoreCase));
            MarkCurrent(NavTestServices, path.EndsWith("/Airline/TestServices.aspx", StringComparison.OrdinalIgnoreCase));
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
