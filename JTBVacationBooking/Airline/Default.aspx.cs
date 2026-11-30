using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using JTBVacationBooking.Airline.Models;

namespace JTBVacationBooking.Airline
{
    public partial class AirlineDefault : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindOverview();
            }
        }

        private void BindOverview()
        {
            AirlineDashboardStats stats = AirlineService.GetDashboardStats();
            LitActiveAirplanes.Text = stats.ActiveAirplanes.ToString(CultureInfo.InvariantCulture);
            LitTotalAirplanes.Text = stats.TotalAirplanes.ToString(CultureInfo.InvariantCulture);
            LitScheduledFlights.Text = stats.ScheduledFlights.ToString("N0", CultureInfo.InvariantCulture);
            LitFlightsToday.Text = stats.FlightsToday.ToString(CultureInfo.InvariantCulture);
            LitConfirmedBookings.Text = stats.ConfirmedBookings.ToString("N0", CultureInfo.InvariantCulture);
            LitAvailableSeats.Text = stats.TotalAvailableSeats.ToString("N0", CultureInfo.InvariantCulture);

            List<FlightRecord> upcoming = AirlineService.GetFlights(null, null, null, 40)
                .Where(f => f.DepartureDateTime >= DateTime.Now && string.Equals(f.Status, "Scheduled", StringComparison.OrdinalIgnoreCase))
                .Take(10)
                .ToList();

            RptUpcomingFlights.DataSource = upcoming;
            RptUpcomingFlights.DataBind();
        }
    }
}
