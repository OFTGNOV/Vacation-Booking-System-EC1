using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI.WebControls;
using JTBVacationBooking.Cruise.Models;

namespace JTBVacationBooking.Cruise
{
    public partial class CruisesPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ResetForm();
                BindCruises();
            }
        }

        private void BindCruises()
        {
            List<CruiseShip> ships = CruiseService.GetAllCruises(false);
            LitCruiseCount.Text = ships.Count.ToString(CultureInfo.InvariantCulture);
            RptCruises.DataSource = ships;
            RptCruises.DataBind();
        }

        protected void BtnSaveCruise_Click(object sender, EventArgs e)
        {
            bool isNew = !string.Equals(HfEditMode.Value, "edit", StringComparison.OrdinalIgnoreCase);
            CruiseShip ship = new CruiseShip
            {
                CruiseId = TxtCruiseId.Text.Trim().ToUpperInvariant(),
                CruiseName = TxtCruiseName.Text.Trim(),
                CruiseLine = TxtCruiseLine.Text.Trim(),
                DeparturePort = TxtDeparturePort.Text.Trim(),
                DestinationRegion = TxtDestinationRegion.Text.Trim(),
                IsActive = ChkIsActive.Checked
            };

            string errorMessage;
            if (!CruiseService.SaveCruise(ship, isNew, out errorMessage))
            {
                ShowStatus(errorMessage, true);
                return;
            }

            ShowStatus((isNew ? "Registered cruise ship " : "Updated cruise ship ") + ship.CruiseName + " (" + ship.CruiseId + ").", false);
            ResetForm();
            BindCruises();
        }

        protected void BtnResetForm_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            ResetForm();
        }

        protected void RptCruises_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string cruiseId = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            if (string.Equals(e.CommandName, "EditCruise", StringComparison.OrdinalIgnoreCase))
            {
                CruiseShip existing = CruiseService.GetCruiseById(cruiseId);
                if (existing == null)
                {
                    ShowStatus("Cruise ship was not found.", true);
                    return;
                }

                HfEditMode.Value = "edit";
                LitFormHeading.Text = "Edit Ship " + existing.CruiseId;
                TxtCruiseId.Text = existing.CruiseId;
                TxtCruiseId.ReadOnly = true;
                TxtCruiseName.Text = existing.CruiseName;
                TxtCruiseLine.Text = existing.CruiseLine;
                TxtDeparturePort.Text = existing.DeparturePort;
                TxtDestinationRegion.Text = existing.DestinationRegion;
                ChkIsActive.Checked = existing.IsActive;
                BtnSaveCruise.Text = "Update Cruise Ship";
                StatusPanel.Visible = false;
            }
            else if (string.Equals(e.CommandName, "DeleteCruise", StringComparison.OrdinalIgnoreCase))
            {
                string errorMessage;
                if (!CruiseService.DeleteCruise(cruiseId, out errorMessage))
                {
                    ShowStatus(errorMessage, true);
                    return;
                }

                if (string.Equals(TxtCruiseId.Text.Trim(), cruiseId, StringComparison.OrdinalIgnoreCase))
                {
                    ResetForm();
                }

                ShowStatus("Deleted cruise ship " + cruiseId + ".", false);
                BindCruises();
            }
        }

        private void ResetForm()
        {
            HfEditMode.Value = "new";
            LitFormHeading.Text = "Register New Cruise Ship";
            TxtCruiseId.Text = string.Empty;
            TxtCruiseId.ReadOnly = false;
            TxtCruiseName.Text = string.Empty;
            TxtCruiseLine.Text = "JTB Ocean Voyages";
            TxtDeparturePort.Text = "Montego Bay, Jamaica";
            TxtDestinationRegion.Text = "Western Caribbean";
            ChkIsActive.Checked = true;
            BtnSaveCruise.Text = "Save Cruise Ship";
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusPanel.Visible = true;
            StatusPanel.CssClass = isError ? "status-banner status-error" : "status-banner status-success";
            LitStatus.Text = message;
        }
    }
}
