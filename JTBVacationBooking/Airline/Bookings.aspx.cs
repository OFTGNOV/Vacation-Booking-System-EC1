using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI.WebControls;
using JTBVacationBooking.Airline.Models;

namespace JTBVacationBooking.Airline
{
    public partial class BookingsPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                string flightParam = Request.QueryString["flightId"];
                if (!string.IsNullOrWhiteSpace(flightParam))
                {
                    TxtFilterFlightId.Text = flightParam.Trim();
                }

                BindBookings();
            }
        }

        private void BindBookings()
        {
            List<FlightBookingRecord> bookings = AirlineService.GetBookings(TxtFilterFlightId.Text, TxtFilterSearch.Text, 200);
            LitBookingCount.Text = bookings.Count.ToString(CultureInfo.InvariantCulture);
            EmptyPanel.Visible = bookings.Count == 0;
            ManifestTablePanel.Visible = bookings.Count > 0;
            RptBookings.DataSource = bookings;
            RptBookings.DataBind();
        }

        protected void BtnSearch_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            BindBookings();
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            TxtFilterFlightId.Text = string.Empty;
            TxtFilterSearch.Text = string.Empty;
            BindBookings();
        }

        protected void RptBookings_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (string.Equals(e.CommandName, "CancelBooking", StringComparison.OrdinalIgnoreCase))
            {
                string bookingCode = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
                string errorMessage;
                if (!AirlineService.CancelBooking(bookingCode, out errorMessage))
                {
                    ShowStatus(errorMessage, true);
                    return;
                }

                ShowStatus("Cancelled booking " + bookingCode + " and released its seat back to inventory.", false);
                BindBookings();
            }
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusPanel.Visible = true;
            StatusPanel.CssClass = isError ? "status-banner status-error" : "status-banner status-success";
            LitStatus.Text = message;
        }
    }
}
