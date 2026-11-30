using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI.WebControls;
using JTBVacationBooking.Airline.Models;

namespace JTBVacationBooking.Airline
{
    public partial class FlightsPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                TxtDepDate.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                FilterDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                PopulateAirplanesDropdown();
                BindFlightsList();
            }
        }

        private void PopulateAirplanesDropdown()
        {
            string current = DdlAirplane.SelectedValue;
            DdlAirplane.Items.Clear();
            List<Airplane> airplanes = AirlineService.GetAllAirplanes(false);
            foreach (Airplane plane in airplanes)
            {
                string label = plane.AirplaneId + " — " + plane.AirlineName + " (" + plane.Model + ", " + plane.SeatCapacity + " seats)" + (plane.IsActive ? string.Empty : " [Inactive]");
                DdlAirplane.Items.Add(new ListItem(label, plane.AirplaneId));
            }

            if (!string.IsNullOrEmpty(current) && DdlAirplane.Items.FindByValue(current) != null)
            {
                DdlAirplane.SelectedValue = current;
            }
        }

        private void BindFlightsList()
        {
            DateTime parsedFilterDate;
            DateTime? filterDate = null;
            if (!string.IsNullOrWhiteSpace(FilterDate.Text) &&
                DateTime.TryParseExact(FilterDate.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedFilterDate))
            {
                filterDate = parsedFilterDate;
            }

            List<FlightRecord> flights = AirlineService.GetFlights(FilterCountry.Text, FilterCity.Text, filterDate, 120);
            LitFlightCount.Text = flights.Count.ToString(CultureInfo.InvariantCulture);
            RptFlights.DataSource = flights;
            RptFlights.DataBind();
        }

        protected void BtnFilter_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            BindFlightsList();
        }

        protected void BtnClearFilter_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            FilterCountry.Text = string.Empty;
            FilterCity.Text = string.Empty;
            FilterDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            BindFlightsList();
        }

        protected void BtnShowAllUpcoming_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            FilterCountry.Text = string.Empty;
            FilterCity.Text = string.Empty;
            FilterDate.Text = string.Empty;
            BindFlightsList();
        }

        protected void BtnSaveFlight_Click(object sender, EventArgs e)
        {
            DateTime depDate;
            if (!DateTime.TryParseExact(TxtDepDate.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out depDate))
            {
                ShowStatus("Choose a valid departure date (yyyy-MM-dd).", true);
                return;
            }

            TimeSpan depTime;
            if (!TimeSpan.TryParse(TxtDepTime.Text.Trim(), CultureInfo.InvariantCulture, out depTime))
            {
                ShowStatus("Choose a valid departure time (HH:mm).", true);
                return;
            }

            decimal price;
            if (!decimal.TryParse(TxtPrice.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            {
                ShowStatus("Enter a valid numeric ticket price (e.g. 315.00).", true);
                return;
            }

            bool isNew = !string.Equals(HfEditMode.Value, "edit", StringComparison.OrdinalIgnoreCase);
            FlightRecord record = new FlightRecord
            {
                FlightId = TxtFlightId.Text.Trim().ToUpperInvariant(),
                AirplaneId = DdlAirplane.SelectedValue,
                DepartureCountry = TxtDepCountry.Text.Trim(),
                DepartureCity = TxtDepCity.Text.Trim(),
                ArrivalCountry = TxtArrCountry.Text.Trim(),
                ArrivalCity = TxtArrCity.Text.Trim(),
                DepartureDateTime = depDate.Date.Add(depTime),
                Price = price,
                Currency = "USD",
                Status = DdlStatus.SelectedValue
            };

            string errorMessage;
            if (!AirlineService.SaveFlight(record, isNew, out errorMessage))
            {
                ShowStatus(errorMessage, true);
                return;
            }

            FilterDate.Text = depDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            ShowStatus((isNew ? "Scheduled flight " : "Updated flight ") + record.FlightId + " for " + record.DepartureDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ".", false);
            ResetForm();
            BindFlightsList();
        }

        protected void BtnResetFlight_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            ResetForm();
        }

        protected void RptFlights_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string flightId = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            if (string.Equals(e.CommandName, "EditFlight", StringComparison.OrdinalIgnoreCase))
            {
                FlightRecord existing = AirlineService.GetFlightById(flightId);
                if (existing == null)
                {
                    ShowStatus("Flight was not found.", true);
                    return;
                }

                PopulateAirplanesDropdown();
                HfEditMode.Value = "edit";
                LitFormHeading.Text = "Edit Flight " + existing.FlightId;
                TxtFlightId.Text = existing.FlightId;
                TxtFlightId.ReadOnly = true;
                if (DdlAirplane.Items.FindByValue(existing.AirplaneId) != null)
                {
                    DdlAirplane.SelectedValue = existing.AirplaneId;
                }
                TxtDepCountry.Text = existing.DepartureCountry;
                TxtDepCity.Text = existing.DepartureCity;
                TxtArrCountry.Text = existing.ArrivalCountry;
                TxtArrCity.Text = existing.ArrivalCity;
                TxtDepDate.Text = existing.DepartureDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                TxtDepTime.Text = existing.DepartureDateTime.ToString("HH:mm", CultureInfo.InvariantCulture);
                TxtPrice.Text = existing.Price.ToString("0.00", CultureInfo.InvariantCulture);
                if (DdlStatus.Items.FindByValue(existing.Status) != null)
                {
                    DdlStatus.SelectedValue = existing.Status;
                }
                BtnSaveFlight.Text = "Update Flight";
                StatusPanel.Visible = false;
            }
            else if (string.Equals(e.CommandName, "DeleteFlight", StringComparison.OrdinalIgnoreCase))
            {
                string errorMessage;
                if (!AirlineService.DeleteFlight(flightId, out errorMessage))
                {
                    ShowStatus(errorMessage, true);
                    return;
                }

                if (string.Equals(TxtFlightId.Text.Trim(), flightId, StringComparison.OrdinalIgnoreCase))
                {
                    ResetForm();
                }

                ShowStatus("Deleted flight " + flightId + ".", false);
                BindFlightsList();
            }
        }

        private void ResetForm()
        {
            HfEditMode.Value = "new";
            LitFormHeading.Text = "Schedule New Flight";
            TxtFlightId.Text = string.Empty;
            TxtFlightId.ReadOnly = false;
            TxtDepCountry.Text = "Jamaica";
            TxtDepCity.Text = "Kingston";
            TxtArrCountry.Text = "United States";
            TxtArrCity.Text = "Miami";
            TxtDepDate.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtDepTime.Text = "11:30";
            TxtPrice.Text = "315.00";
            DdlStatus.SelectedValue = "Scheduled";
            BtnSaveFlight.Text = "Save Flight";
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusPanel.Visible = true;
            StatusPanel.CssClass = isError ? "status-banner status-error" : "status-banner status-success";
            LitStatus.Text = message;
        }
    }
}
