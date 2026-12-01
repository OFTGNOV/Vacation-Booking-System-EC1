using System;
using System.Globalization;
using JTBVacationBooking.Cruise.Models;

namespace JTBVacationBooking.Cruise
{
    public partial class CruiseDefault : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try
            {
                CruiseDashboardStats stats = CruiseService.GetDashboardStats();
                LitActiveCruises.Text = stats.ActiveCruises.ToString(CultureInfo.InvariantCulture);
                LitTotalCruises.Text = stats.TotalCruises.ToString(CultureInfo.InvariantCulture);
                LitAvailableCabins.Text = stats.AvailableCabins.ToString("N0", CultureInfo.InvariantCulture);
                LitTotalCabins.Text = stats.TotalCabins.ToString("N0", CultureInfo.InvariantCulture);
                LitConfirmedBookings.Text = stats.ConfirmedBookings.ToString("N0", CultureInfo.InvariantCulture);
                LitRoomCategories.Text = stats.RoomCategories.ToString(CultureInfo.InvariantCulture);

                RptFleet.DataSource = CruiseService.GetAllCruises(false);
                RptFleet.DataBind();
            }
            catch (Exception ex)
            {
                VacationDatabaseHelper.LogDiagnosticError("Cruise/Default.aspx", ex);
                StatusPanel.Visible = true;
                LitStatus.Text = "The cruise database could not be loaded. Check App_Data/last-error.log.";
            }
        }
    }
}
