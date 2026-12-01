using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI.WebControls;
using JTBVacationBooking.Cruise.Models;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Cruise
{
    public partial class RoomsPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                TxtCheckInInspect.Text = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                TxtCheckOutInspect.Text = DateTime.Today.AddDays(9).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                PopulateDropdowns();
                ResetRoomTypeForm();
                ResetCabinForm();
                BindRoomTypes();
                BindCabins();
            }
        }

        protected string GetAvailabilityPillClass(object statusObj)
        {
            string status = Convert.ToString(statusObj, CultureInfo.InvariantCulture);
            if (string.Equals(status, "Maintenance", StringComparison.OrdinalIgnoreCase))
            {
                return "pill-maintenance";
            }
            if (string.Equals(status, "Booked for Dates", StringComparison.OrdinalIgnoreCase))
            {
                return "pill-booked";
            }
            return "pill-available";
        }

        private void PopulateDropdowns()
        {
            string selCabinCruise = DdlCabinCruise.SelectedValue;
            string selBatchCruise = DdlBatchCruise.SelectedValue;
            string selFilterShip = DdlFilterShip.SelectedValue;
            string selCabinType = DdlCabinRoomType.SelectedValue;
            string selBatchType = DdlBatchRoomType.SelectedValue;
            string selFilterType = DdlFilterType.SelectedValue;

            List<CruiseShip> ships = CruiseService.GetAllCruises(false);
            List<RoomTypeRecord> types = CruiseService.GetAllRoomTypes();

            DdlCabinCruise.Items.Clear();
            DdlBatchCruise.Items.Clear();
            DdlFilterShip.Items.Clear();
            DdlFilterShip.Items.Add(new ListItem("All Ships", string.Empty));

            foreach (CruiseShip ship in ships)
            {
                string label = ship.CruiseName + " (" + ship.CruiseId + ")" + (ship.IsActive ? string.Empty : " [Inactive]");
                DdlCabinCruise.Items.Add(new ListItem(label, ship.CruiseId));
                DdlBatchCruise.Items.Add(new ListItem(label, ship.CruiseId));
                DdlFilterShip.Items.Add(new ListItem(ship.CruiseName, ship.CruiseId));
            }

            DdlCabinRoomType.Items.Clear();
            DdlBatchRoomType.Items.Clear();
            DdlFilterType.Items.Clear();
            DdlFilterType.Items.Add(new ListItem("All Room Types", string.Empty));

            foreach (RoomTypeRecord rt in types)
            {
                string label = rt.TypeName + " (" + rt.RoomTypeId + " · USD " + rt.DefaultNightlyRate.ToString("N2", CultureInfo.InvariantCulture) + ")";
                DdlCabinRoomType.Items.Add(new ListItem(label, rt.RoomTypeId));
                DdlBatchRoomType.Items.Add(new ListItem(label, rt.RoomTypeId));
                DdlFilterType.Items.Add(new ListItem(rt.TypeName, rt.RoomTypeId));
            }

            RestoreSelection(DdlCabinCruise, selCabinCruise);
            RestoreSelection(DdlBatchCruise, selBatchCruise);
            RestoreSelection(DdlFilterShip, selFilterShip);
            RestoreSelection(DdlCabinRoomType, selCabinType);
            RestoreSelection(DdlBatchRoomType, selBatchType);
            RestoreSelection(DdlFilterType, selFilterType);
        }

        private static void RestoreSelection(DropDownList ddl, string value)
        {
            if (!string.IsNullOrEmpty(value) && ddl.Items.FindByValue(value) != null)
            {
                ddl.SelectedValue = value;
            }
        }

        private void BindRoomTypes()
        {
            List<RoomTypeRecord> types = CruiseService.GetAllRoomTypes();
            LitRoomTypeCount.Text = types.Count.ToString(CultureInfo.InvariantCulture);
            RptRoomTypes.DataSource = types;
            RptRoomTypes.DataBind();
        }

        private void BindCabins()
        {
            DateTime parsedIn;
            DateTime parsedOut;
            DateTime? checkIn = null;
            DateTime? checkOut = null;

            if (WebServiceUtility.TryParseIsoDate(TxtCheckInInspect.Text.Trim(), out parsedIn) &&
                WebServiceUtility.TryParseIsoDate(TxtCheckOutInspect.Text.Trim(), out parsedOut) &&
                parsedOut.Date > parsedIn.Date)
            {
                checkIn = parsedIn;
                checkOut = parsedOut;
            }

            List<CruiseRoomRecord> cabins = CruiseService.GetRooms(DdlFilterShip.SelectedValue, DdlFilterType.SelectedValue, checkIn, checkOut);
            LitCabinCount.Text = cabins.Count.ToString(CultureInfo.InvariantCulture);
            RptCabins.DataSource = cabins;
            RptCabins.DataBind();
        }

        protected void BtnSaveRoomType_Click(object sender, EventArgs e)
        {
            int maxOccupancy;
            if (!int.TryParse(TxtMaxOccupancy.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out maxOccupancy))
            {
                ShowStatus("Enter a valid max occupancy between 1 and 10.", true);
                return;
            }

            decimal defaultRate;
            if (!decimal.TryParse(TxtDefaultRate.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out defaultRate))
            {
                ShowStatus("Enter a valid default nightly rate (e.g. 185.00).", true);
                return;
            }

            bool isNew = !string.Equals(HfRoomTypeMode.Value, "edit", StringComparison.OrdinalIgnoreCase);
            RoomTypeRecord record = new RoomTypeRecord
            {
                RoomTypeId = TxtRoomTypeId.Text.Trim().ToUpperInvariant(),
                TypeName = TxtTypeName.Text.Trim(),
                Description = TxtDescription.Text.Trim(),
                MaxOccupancy = maxOccupancy,
                DefaultNightlyRate = defaultRate,
                Currency = "USD"
            };

            string errorMessage;
            if (!CruiseService.SaveRoomType(record, isNew, out errorMessage))
            {
                ShowStatus(errorMessage, true);
                return;
            }

            ShowStatus((isNew ? "Added room category " : "Updated room category ") + record.TypeName + " (" + record.RoomTypeId + ").", false);
            ResetRoomTypeForm();
            PopulateDropdowns();
            BindRoomTypes();
            BindCabins();
        }

        protected void BtnResetRoomType_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            ResetRoomTypeForm();
        }

        protected void RptRoomTypes_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string roomTypeId = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            if (string.Equals(e.CommandName, "EditRoomType", StringComparison.OrdinalIgnoreCase))
            {
                RoomTypeRecord existing = CruiseService.GetRoomTypeById(roomTypeId);
                if (existing == null)
                {
                    ShowStatus("Room type was not found.", true);
                    return;
                }

                HfRoomTypeMode.Value = "edit";
                LitRoomTypeHeading.Text = "Edit Room Type " + existing.RoomTypeId;
                TxtRoomTypeId.Text = existing.RoomTypeId;
                TxtRoomTypeId.ReadOnly = true;
                TxtTypeName.Text = existing.TypeName;
                TxtMaxOccupancy.Text = existing.MaxOccupancy.ToString(CultureInfo.InvariantCulture);
                TxtDefaultRate.Text = existing.DefaultNightlyRate.ToString("0.00", CultureInfo.InvariantCulture);
                TxtDescription.Text = existing.Description;
                BtnSaveRoomType.Text = "Update Room Type";
                StatusPanel.Visible = false;
            }
            else if (string.Equals(e.CommandName, "DeleteRoomType", StringComparison.OrdinalIgnoreCase))
            {
                string errorMessage;
                if (!CruiseService.DeleteRoomType(roomTypeId, out errorMessage))
                {
                    ShowStatus(errorMessage, true);
                    return;
                }

                if (string.Equals(TxtRoomTypeId.Text.Trim(), roomTypeId, StringComparison.OrdinalIgnoreCase))
                {
                    ResetRoomTypeForm();
                }

                ShowStatus("Deleted room category " + roomTypeId + ".", false);
                PopulateDropdowns();
                BindRoomTypes();
            }
        }

        protected void BtnSaveCabin_Click(object sender, EventArgs e)
        {
            int deckNumber;
            if (!int.TryParse(TxtDeckNumber.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out deckNumber))
            {
                ShowStatus("Enter a valid deck number between 1 and 20.", true);
                return;
            }

            decimal rate;
            if (!decimal.TryParse(TxtCabinRate.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out rate))
            {
                ShowStatus("Enter a valid numeric nightly rate (e.g. 195.00).", true);
                return;
            }

            bool isNew = !string.Equals(HfCabinMode.Value, "edit", StringComparison.OrdinalIgnoreCase);
            int roomId = 0;
            int.TryParse(HfEditRoomId.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out roomId);

            CruiseRoomRecord room = new CruiseRoomRecord
            {
                RoomId = roomId,
                CruiseId = DdlCabinCruise.SelectedValue,
                RoomTypeId = DdlCabinRoomType.SelectedValue,
                RoomNumber = TxtRoomNumber.Text.Trim(),
                DeckNumber = deckNumber,
                NightlyRate = rate,
                IsAvailable = ChkCabinAvailable.Checked
            };

            string errorMessage;
            if (!CruiseService.SaveRoom(room, isNew, out errorMessage))
            {
                ShowStatus(errorMessage, true);
                return;
            }

            ShowStatus((isNew ? "Registered cabin " : "Updated cabin ") + room.RoomNumber + " on " + room.CruiseId + ".", false);
            ResetCabinForm();
            BindRoomTypes();
            BindCabins();
        }

        protected void BtnResetCabin_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            ResetCabinForm();
        }

        protected void BtnBatchCreate_Click(object sender, EventArgs e)
        {
            int deck;
            int startNum;
            int count;
            decimal rate;

            if (!int.TryParse(TxtBatchDeck.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out deck) ||
                !int.TryParse(TxtBatchStartNumber.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out startNum) ||
                !int.TryParse(TxtBatchCount.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out count) ||
                !decimal.TryParse(TxtBatchRate.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out rate))
            {
                ShowStatus("Enter valid numeric values for deck, starting room number, cabin count, and nightly rate.", true);
                return;
            }

            int createdCount;
            string errorMessage;
            if (!CruiseService.BatchCreateRooms(DdlBatchCruise.SelectedValue, DdlBatchRoomType.SelectedValue, deck, startNum, count, rate, out createdCount, out errorMessage))
            {
                ShowStatus(errorMessage, true);
                return;
            }

            ShowStatus("Created " + createdCount + " cabin(s) (" + startNum + "–" + (startNum + createdCount - 1) + ") on " + DdlBatchCruise.SelectedValue + ".", false);
            BindRoomTypes();
            BindCabins();
        }

        protected void BtnInspectCabins_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            DateTime parsedIn;
            DateTime parsedOut;
            if (!string.IsNullOrWhiteSpace(TxtCheckInInspect.Text) || !string.IsNullOrWhiteSpace(TxtCheckOutInspect.Text))
            {
                if (!WebServiceUtility.TryParseIsoDate(TxtCheckInInspect.Text.Trim(), out parsedIn) ||
                    !WebServiceUtility.TryParseIsoDate(TxtCheckOutInspect.Text.Trim(), out parsedOut) ||
                    parsedOut.Date <= parsedIn.Date)
                {
                    ShowStatus("Enter valid Check-in and later Check-out dates (yyyy-MM-dd) to inspect date availability.", true);
                }
            }
            BindCabins();
        }

        protected void BtnClearInspect_Click(object sender, EventArgs e)
        {
            StatusPanel.Visible = false;
            DdlFilterShip.SelectedIndex = 0;
            DdlFilterType.SelectedIndex = 0;
            TxtCheckInInspect.Text = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtCheckOutInspect.Text = DateTime.Today.AddDays(9).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            BindCabins();
        }

        protected void RptCabins_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int roomId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out roomId))
            {
                return;
            }

            if (string.Equals(e.CommandName, "EditCabin", StringComparison.OrdinalIgnoreCase))
            {
                CruiseRoomRecord existing = CruiseService.GetRoomById(roomId);
                if (existing == null)
                {
                    ShowStatus("Cabin was not found.", true);
                    return;
                }

                PopulateDropdowns();
                HfCabinMode.Value = "edit";
                HfEditRoomId.Value = existing.RoomId.ToString(CultureInfo.InvariantCulture);
                LitCabinHeading.Text = "Edit Cabin " + existing.RoomNumber + " (" + existing.CruiseId + ")";
                RestoreSelection(DdlCabinCruise, existing.CruiseId);
                RestoreSelection(DdlCabinRoomType, existing.RoomTypeId);
                TxtRoomNumber.Text = existing.RoomNumber;
                TxtDeckNumber.Text = existing.DeckNumber.ToString(CultureInfo.InvariantCulture);
                TxtCabinRate.Text = existing.NightlyRate.ToString("0.00", CultureInfo.InvariantCulture);
                ChkCabinAvailable.Checked = existing.IsAvailable;
                BtnSaveCabin.Text = "Update Cabin";
                StatusPanel.Visible = false;
            }
            else if (string.Equals(e.CommandName, "ToggleCabin", StringComparison.OrdinalIgnoreCase))
            {
                if (!CruiseService.ToggleRoomAvailability(roomId))
                {
                    ShowStatus("Could not toggle cabin availability.", true);
                    return;
                }

                ShowStatus("Updated cabin maintenance / availability status.", false);
                BindCabins();
            }
            else if (string.Equals(e.CommandName, "DeleteCabin", StringComparison.OrdinalIgnoreCase))
            {
                string errorMessage;
                if (!CruiseService.DeleteRoom(roomId, out errorMessage))
                {
                    ShowStatus(errorMessage, true);
                    return;
                }

                if (HfEditRoomId.Value == roomId.ToString(CultureInfo.InvariantCulture))
                {
                    ResetCabinForm();
                }

                ShowStatus("Deleted cabin record #" + roomId + ".", false);
                BindRoomTypes();
                BindCabins();
            }
        }

        private void ResetRoomTypeForm()
        {
            HfRoomTypeMode.Value = "new";
            LitRoomTypeHeading.Text = "Add Room Category";
            TxtRoomTypeId.Text = string.Empty;
            TxtRoomTypeId.ReadOnly = false;
            TxtTypeName.Text = string.Empty;
            TxtMaxOccupancy.Text = "2";
            TxtDefaultRate.Text = "185.00";
            TxtDescription.Text = string.Empty;
            BtnSaveRoomType.Text = "Save Room Type";
        }

        private void ResetCabinForm()
        {
            HfCabinMode.Value = "new";
            HfEditRoomId.Value = "0";
            LitCabinHeading.Text = "Register Single Cabin";
            TxtRoomNumber.Text = string.Empty;
            TxtDeckNumber.Text = "3";
            TxtCabinRate.Text = "195.00";
            ChkCabinAvailable.Checked = true;
            BtnSaveCabin.Text = "Save Cabin";
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusPanel.Visible = true;
            StatusPanel.CssClass = isError ? "status-banner status-error" : "status-banner status-success";
            LitStatus.Text = message;
        }
    }
}
