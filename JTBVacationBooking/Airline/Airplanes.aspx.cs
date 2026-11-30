using System;
using System.Globalization;
using System.Web.UI.WebControls;
using JTBVacationBooking.Airline.Models;

namespace JTBVacationBooking.Airline
{
    public partial class AirplanesPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindFleet();
            }
        }

        private void BindFleet()
        {
            RptAirplanes.DataSource = AirlineService.GetAllAirplanes(false);
            RptAirplanes.DataBind();
        }

        protected void BtnSaveAirplane_Click(object sender, EventArgs e)
        {
            int rows;
            int perRow;
            if (!int.TryParse(TxtSeatRows.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out rows))
            {
                ShowStatus("Enter a numeric seat row count between 1 and 60.", true);
                return;
            }

            if (!int.TryParse(DdlSeatsPerRow.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out perRow))
            {
                ShowStatus("Select a valid seats-per-row count.", true);
                return;
            }

            bool isNew = !string.Equals(HfEditMode.Value, "edit", StringComparison.OrdinalIgnoreCase);
            Airplane model = new Airplane
            {
                AirplaneId = TxtAirplaneId.Text.Trim().ToUpperInvariant(),
                AirlineName = TxtAirlineName.Text.Trim(),
                Model = TxtModel.Text.Trim(),
                SeatRows = rows,
                SeatsPerRow = perRow,
                IsActive = ChkIsActive.Checked
            };

            string errorMessage;
            if (!AirlineService.SaveAirplane(model, isNew, out errorMessage))
            {
                ShowStatus(errorMessage, true);
                return;
            }

            ShowStatus((isNew ? "Added airplane " : "Updated airplane ") + model.AirplaneId + " (" + (rows * perRow) + " seats).", false);
            ResetForm();
            BindFleet();
        }

        protected void BtnResetForm_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            ResetForm();
        }

        protected void RptAirplanes_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string id = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            if (string.Equals(e.CommandName, "EditAirplane", StringComparison.OrdinalIgnoreCase))
            {
                Airplane existing = AirlineService.GetAirplaneById(id);
                if (existing == null)
                {
                    ShowStatus("Airplane not found.", true);
                    return;
                }

                HfEditMode.Value = "edit";
                LitFormHeading.Text = "Edit Airplane " + existing.AirplaneId;
                TxtAirplaneId.Text = existing.AirplaneId;
                TxtAirplaneId.ReadOnly = true;
                TxtAirlineName.Text = existing.AirlineName;
                TxtModel.Text = existing.Model;
                TxtSeatRows.Text = existing.SeatRows.ToString(CultureInfo.InvariantCulture);
                if (DdlSeatsPerRow.Items.FindByValue(existing.SeatsPerRow.ToString(CultureInfo.InvariantCulture)) != null)
                {
                    DdlSeatsPerRow.SelectedValue = existing.SeatsPerRow.ToString(CultureInfo.InvariantCulture);
                }
                ChkIsActive.Checked = existing.IsActive;
                BtnSaveAirplane.Text = "Update Airplane";
                StatusPanel.Visible = false;
            }
            else if (string.Equals(e.CommandName, "DeleteAirplane", StringComparison.OrdinalIgnoreCase))
            {
                string errorMessage;
                if (!AirlineService.DeleteAirplane(id, out errorMessage))
                {
                    ShowStatus(errorMessage, true);
                    return;
                }

                if (string.Equals(TxtAirplaneId.Text.Trim(), id, StringComparison.OrdinalIgnoreCase))
                {
                    ResetForm();
                }

                ShowStatus("Deleted airplane " + id + ".", false);
                BindFleet();
            }
        }

        private void ResetForm()
        {
            HfEditMode.Value = "new";
            LitFormHeading.Text = "Register New Airplane";
            TxtAirplaneId.Text = string.Empty;
            TxtAirplaneId.ReadOnly = false;
            TxtAirlineName.Text = string.Empty;
            TxtModel.Text = string.Empty;
            TxtSeatRows.Text = "24";
            DdlSeatsPerRow.SelectedValue = "6";
            ChkIsActive.Checked = true;
            BtnSaveAirplane.Text = "Save Airplane";
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusPanel.Visible = true;
            StatusPanel.CssClass = isError ? "status-banner status-error" : "status-banner status-success";
            LitStatus.Text = message;
        }
    }
}
