using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI.WebControls;
using JTBVacationBooking.Cruise.Models;

namespace JTBVacationBooking.Cruise
{
    public partial class BookingsPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                PopulateFilters();
                BindBookings();
            }
        }

        private void PopulateFilters()
        {
            DdlFilterCruise.Items.Clear();
            DdlFilterCruise.Items.Add(new ListItem("All Cruise Ships", string.Empty));
            foreach (CruiseShip ship in CruiseService.GetAllCruises(false))
            {
                DdlFilterCruise.Items.Add(new ListItem(ship.CruiseName + " (" + ship.CruiseId + ")", ship.CruiseId));
            }

            DdlFilterRoomType.Items.Clear();
            DdlFilterRoomType.Items.Add(new ListItem("All Room Categories", string.Empty));
            foreach (RoomTypeRecord rt in CruiseService.GetAllRoomTypes())
            {
                DdlFilterRoomType.Items.Add(new ListItem(rt.TypeName, rt.RoomTypeId));
            }
        }

        private void BindBookings()
        {
            List<CruiseBookingRecord> list = CruiseService.GetBookings(
                DdlFilterCruise.SelectedValue,
                DdlFilterRoomType.SelectedValue,
                TxtFilterSearch.Text,
                150);

            LitBookingCount.Text = list.Count.ToString(CultureInfo.InvariantCulture);
            EmptyPanel.Visible = list.Count == 0;
            ManifestTablePanel.Visible = list.Count > 0;
            RptBookings.DataSource = list;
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
            DdlFilterCruise.SelectedIndex = 0;
            DdlFilterRoomType.SelectedIndex = 0;
            TxtFilterSearch.Text = string.Empty;
            BindBookings();
        }

        protected void RptBookings_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "CancelBooking", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string bookingCode = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            string errorMessage;
            if (!CruiseService.CancelBooking(bookingCode, out errorMessage))
            {
                ShowStatus(errorMessage, true);
                return;
            }

            ShowStatus("Cancelled booking " + bookingCode + ". Cabin dates have been released for new reservations.", false);
            BindBookings();
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusPanel.Visible = true;
            StatusPanel.CssClass = isError ? "status-banner status-error" : "status-banner status-success";
            LitStatus.Text = message;
        }
    }
}
