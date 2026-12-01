using System;
using System.Globalization;
using System.Configuration;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Web;
using System.Web.UI.WebControls;

namespace JTBVacationBooking
{
    public partial class SearchResults : System.Web.UI.Page
    {
        protected string DepartureCountry { get; private set; }
        protected string DepartureCity { get; private set; }
        protected string DestinationCountry { get; private set; }
        protected string DestinationCity { get; private set; }
        protected DateTime StartDateValue { get; private set; }
        protected DateTime EndDateValue { get; private set; }
        protected int AdultsCount { get; private set; }

        protected void Page_Init(object sender, EventArgs e)
        {
            ViewStateUserKey = Session.SessionID;
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["UserId"] == null)
            {
                Response.Redirect("~/Login.aspx", true);
                return;
            }

            if (!LoadSearchCriteria())
            {
                Response.Redirect("~/Default.aspx", true);
                return;
            }

            SearchSummary.Text = "<p class='search-summary'>" +
                HttpUtility.HtmlEncode(DepartureCity + ", " + DepartureCountry) +
                " <span>&rarr;</span> " +
                HttpUtility.HtmlEncode(DestinationCity + ", " + DestinationCountry) +
                " &nbsp;&middot;&nbsp; " +
                StartDateValue.ToString("dd MMM yyyy") + " &ndash; " +
                EndDateValue.ToString("dd MMM yyyy") +
                " &nbsp;&middot;&nbsp; " + AdultsCount + (AdultsCount == 1 ? " adult" : " adults") +
                "</p>";

            if (!IsPostBack)
            {
                BindServiceSearchResults();
                ViewState["SearchKey"] = SearchKey();
            }
            else if (!String.Equals(ViewState["SearchKey"] as string, SearchKey(), StringComparison.Ordinal))
            {
                Response.Redirect("~/Default.aspx", true);
                return;
            }
        }

        private string SearchKey()
        {
            return new JavaScriptSerializer().Serialize(new object[] { DepartureCountry, DepartureCity,
                DestinationCountry, DestinationCity, StartDateValue, EndDateValue, AdultsCount, Session["UserId"] });
        }

        private string FallbackServiceMode
        {
            get { return ConfigurationManager.AppSettings["VacationServiceMode"] ?? "Demo"; }
        }

        private bool IsAirlineDemoMode
        {
            get
            {
                string mode = ConfigurationManager.AppSettings["AirlineServiceMode"] ?? FallbackServiceMode;
                return String.Equals(mode, "Demo", StringComparison.OrdinalIgnoreCase);
            }
        }

        private bool IsCruiseDemoMode
        {
            get
            {
                string mode = ConfigurationManager.AppSettings["CruiseServiceMode"] ?? FallbackServiceMode;
                return String.Equals(mode, "Demo", StringComparison.OrdinalIgnoreCase);
            }
        }

        private void BindServiceSearchResults()
        {
            if (!IsAirlineDemoMode && !IsCruiseDemoMode)
            {
                ServiceNotice.Text = "Live Service Mode: Flights (AirlineSystem.mdf) & Cruises (CruiseSystem.mdf) are connected to live SQL Server web services.";
            }
            else if (!IsAirlineDemoMode && IsCruiseDemoMode)
            {
                ServiceNotice.Text = "Airline Service: LIVE (SQL Server LocalDB AirlineSystem.mdf) · Cruise Service: Demo (local mock until Member 4 connects).";
            }
            else if (IsAirlineDemoMode && !IsCruiseDemoMode)
            {
                ServiceNotice.Text = "Airline Service: Demo · Cruise Service: LIVE.";
            }
            else
            {
                ServiceNotice.Text = "Demo mode: search and booking use simulated HTTP services. No real reservations are made.";
            }

            BindFlights(DepartureFlights, DepartureStatus, DepartureCountry, DepartureCity, StartDateValue);
            BindFlights(ReturnFlights, ReturnStatus, DestinationCountry, DestinationCity, EndDateValue);
            BindCruises();
        }

        private string GetEndpoint(string setting, string operation, bool useDemo)
        {
            if (useDemo)
            {
                if (!Request.IsLocal || !Request.Url.IsLoopback)
                    throw new InvalidOperationException("Demo mode requires a local loopback URL.");
                return Request.Url.GetLeftPart(UriPartial.Authority) +
                    ResolveUrl("~/Services/VacationDemoServices.ashx") + "?operation=" + operation;
            }

            string modeSetting = (operation == "flights" || operation == "bookFlight") ? "AirlineServiceMode" : "CruiseServiceMode";
            string configuredMode = ConfigurationManager.AppSettings[modeSetting] ?? FallbackServiceMode;
            if (!String.Equals(configuredMode, "Live", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Unknown service mode.");

            string endpoint = (ConfigurationManager.AppSettings[setting] ?? "").Trim();
            if (String.IsNullOrWhiteSpace(endpoint))
                throw new InvalidOperationException("Service endpoint not configured.");

            if (endpoint.StartsWith("~/", StringComparison.Ordinal) || endpoint.StartsWith("/", StringComparison.Ordinal))
            {
                if (!Request.Url.IsLoopback && !Request.IsSecureConnection)
                    throw new InvalidOperationException("Relative live service endpoints require HTTPS or local loopback HTTP.");
                return Request.Url.GetLeftPart(UriPartial.Authority) + ResolveUrl(endpoint);
            }

            return endpoint;
        }

        private static T GetJson<T>(string endpoint, IDictionary<string, string> parameters)
        {
            UriBuilder url = new UriBuilder(endpoint);
            if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("Only HTTP and HTTPS endpoints are supported.");
            var query = HttpUtility.ParseQueryString(url.Query);
            foreach (var parameter in parameters) query[parameter.Key] = parameter.Value;
            url.Query = query.ToString();
            var request = (HttpWebRequest)WebRequest.Create(url.Uri);
            request.Method = "GET";
            request.Accept = "application/json";
            request.Timeout = 8000;
            request.ReadWriteTimeout = 8000;
            request.AllowAutoRedirect = false;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                string json = reader.ReadToEnd();
                return new JavaScriptSerializer().Deserialize<T>(json);
            }
        }

        private void BindFlights(RadioButtonList list, Literal status, string country, string city, DateTime date)
        {
            list.Items.Clear();
            try
            {
                var flights = GetJson<List<FlightOption>>(GetEndpoint("AirlineAvailabilityUrl", "flights", IsAirlineDemoMode),
                    new Dictionary<string, string> {
                        { "country", country }, { "city", city }, { "date", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }
                    });
                if (flights == null) throw new InvalidOperationException("Missing flight list.");
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var flight in flights)
                {
                    DateTime departure;
                    if (flight == null || String.IsNullOrWhiteSpace(flight.flight_id) ||
                        String.IsNullOrWhiteSpace(flight.airplane_id) || !flight.price.HasValue || flight.price.Value < 0 ||
                        !DateTime.TryParse(flight.departure_date_time, CultureInfo.InvariantCulture, DateTimeStyles.None, out departure))
                        throw new InvalidOperationException("Invalid flight data.");
                    if (departure.Date != date.Date) continue;
                    if (!ids.Add(flight.flight_id)) throw new InvalidOperationException("Duplicate flight ID.");

                    string currency = String.IsNullOrWhiteSpace(flight.currency) ? "USD " : flight.currency + " ";
                    string carrierInfo = !String.IsNullOrWhiteSpace(flight.airline_name)
                        ? flight.airline_name + " (" + flight.airplane_id + ")"
                        : "Airplane " + flight.airplane_id;
                    string seatsNote = flight.available_seats.HasValue
                        ? " | " + flight.available_seats.Value + " seats open"
                        : "";

                    AddOption(list, flight.flight_id,
                        "Flight " + flight.flight_id + " | " + carrierInfo +
                        " | " + departure.ToString("dd MMM yyyy, HH:mm") + " | " + currency +
                        flight.price.Value.ToString("N2", CultureInfo.InvariantCulture) + seatsNote);
                }
                status.Text = list.Items.Count == 0 ? "No flights available for this location and date." : "";
            }
            catch (Exception ex)
            {
                list.Items.Clear();
                System.Diagnostics.Trace.TraceWarning("Flight availability request failed: " + ex.GetType().Name);
                status.Text = "The airline service is unavailable or returned invalid results. Please try again.";
            }
        }

        private void BindCruises()
        {
            CruiseRooms.Items.Clear();
            ViewState["RoomTypes"] = null;
            ViewState["CruiseNames"] = null;
            try
            {
                var results = GetJson<object[]>(GetEndpoint("CruiseAvailabilityUrl", "cruises", IsCruiseDemoMode),
                    new Dictionary<string, string> {
                        { "check_in_date", StartDateValue.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) },
                        { "check_out_date", EndDateValue.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }
                    });
                if (results == null) throw new InvalidOperationException("Missing cruise list.");
                var roomTypes = new List<string>();
                var cruiseNames = new List<string>();
                foreach (object result in results)
                {
                    string roomType = result as string;
                    string cruiseName = null;
                    string extras = "";
                    var fields = result as IDictionary<string, object>;
                    if (fields != null)
                    {
                        object value;
                        if (fields.TryGetValue("room_type", out value)) roomType = value as string;
                        if (fields.TryGetValue("cruise_name", out value)) cruiseName = value as string;
                        extras = CruiseExtras(fields);
                    }
                    if (String.IsNullOrWhiteSpace(roomType)) throw new InvalidOperationException("Invalid room type.");
                    string description = (String.IsNullOrWhiteSpace(cruiseName) ? roomType : cruiseName + " - " + roomType) + extras;
                    AddOption(CruiseRooms, CruiseRooms.Items.Count.ToString(CultureInfo.InvariantCulture), description);
                    roomTypes.Add(roomType);
                    cruiseNames.Add(cruiseName ?? "");
                }
                ViewState["RoomTypes"] = roomTypes.ToArray();
                ViewState["CruiseNames"] = cruiseNames.ToArray();
                CruiseStatus.Text = CruiseRooms.Items.Count == 0 ? "No cruise rooms available for these dates." : "";
            }
            catch (Exception ex)
            {
                CruiseRooms.Items.Clear();
                System.Diagnostics.Trace.TraceWarning("Cruise availability request failed: " + ex.GetType().Name);
                CruiseStatus.Text = "The cruise service is unavailable or returned invalid results. Please try again.";
            }
        }

        // Optional enrichment from the live Cruise service; absent fields are simply skipped.
        private static string CruiseExtras(IDictionary<string, object> fields)
        {
            var parts = new List<string>();
            string currency = (ReadField(fields, "currency") as string) ?? "USD";
            decimal nightly, total;
            int occupancy, open;
            if (TryReadDecimal(fields, "nightly_rate", out nightly))
            {
                string rate = currency + " " + nightly.ToString("N2", CultureInfo.InvariantCulture) + "/night";
                if (TryReadDecimal(fields, "total_price", out total))
                    rate += " (" + currency + " " + total.ToString("N2", CultureInfo.InvariantCulture) + " total)";
                parts.Add(rate);
            }
            if (TryReadInt(fields, "max_occupancy", out occupancy) && occupancy > 0)
                parts.Add("Up to " + occupancy + (occupancy == 1 ? " guest" : " guests"));
            if (TryReadInt(fields, "available_rooms", out open))
                parts.Add(open + (open == 1 ? " room open" : " rooms open"));
            return parts.Count == 0 ? "" : " | " + String.Join(" | ", parts);
        }

        private static object ReadField(IDictionary<string, object> fields, string key)
        {
            object value;
            return fields.TryGetValue(key, out value) ? value : null;
        }

        private static bool TryReadDecimal(IDictionary<string, object> fields, string key, out decimal result)
        {
            result = 0m;
            object value = ReadField(fields, key);
            if (value == null) return false;
            try { result = Convert.ToDecimal(value, CultureInfo.InvariantCulture); return result >= 0; }
            catch (Exception) { return false; }
        }

        private static bool TryReadInt(IDictionary<string, object> fields, string key, out int result)
        {
            result = 0;
            object value = ReadField(fields, key);
            if (value == null) return false;
            try { result = Convert.ToInt32(value, CultureInfo.InvariantCulture); return result >= 0; }
            catch (Exception) { return false; }
        }

        public class FlightOption
        {
            public string airplane_id { get; set; }
            public string flight_id { get; set; }
            public string departure_date_time { get; set; }
            public decimal? price { get; set; }
            public string currency { get; set; }
            public string airline_name { get; set; }
            public string aircraft_model { get; set; }
            public int? available_seats { get; set; }
        }

        private static void AddOption(RadioButtonList list, string id, string description)
        {
            list.Items.Add(new ListItem(HttpUtility.HtmlEncode(description), id));
        }

        protected void ReviewButton_Click(object sender, EventArgs e)
        {
            BookingPanel.Visible = false;
            if (DepartureFlights.SelectedItem == null || ReturnFlights.SelectedItem == null ||
                CruiseRooms.SelectedItem == null)
            {
                SelectionMessage.Text = "Please select a departure flight, a return flight and a cruise room.";
                return;
            }

            if (ViewState["Attempted"] is bool && (bool)ViewState["Attempted"])
            {
                SelectionMessage.Text = "A booking was already attempted for this page. Do not repeat a partial booking; check its outcome first.";
                return;
            }
            ViewState["ReviewedSelection"] = SelectionKey();
            string token = Guid.NewGuid().ToString("N");
            ViewState["BookingToken"] = token;
            Session["Member2BookingToken"] = token;
            BookingPanel.Visible = true;
            BookButton.Enabled = true;
            Panel[] panels = { Passenger1, Passenger2, Passenger3, Passenger4, Passenger5, Passenger6, Passenger7, Passenger8 };
            for (int i = 0; i < panels.Length; i++) panels[i].Visible = i < AdultsCount;
            SelectionMessage.Text = "Selected departure: " + HttpUtility.HtmlDecode(DepartureFlights.SelectedItem.Text) +
                "\nSelected return: " + HttpUtility.HtmlDecode(ReturnFlights.SelectedItem.Text) +
                "\nSelected cruise: " + HttpUtility.HtmlDecode(CruiseRooms.SelectedItem.Text) +
                "\nAdults: " + AdultsCount + "\nEnter adult passenger details below and confirm your booking.";
        }

        private string SelectionKey()
        {
            return new JavaScriptSerializer().Serialize(new[] { DepartureFlights.SelectedValue, ReturnFlights.SelectedValue, CruiseRooms.SelectedValue });
        }

        private static BookingReply PostBooking(string endpoint, IDictionary<string, string> data)
        {
            var uri = new Uri(endpoint);
            if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
                throw new InvalidOperationException("Booking requires HTTPS or local HTTP.");
            byte[] bytes = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(data));
            var request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "POST";
            request.ContentType = "application/json; charset=utf-8";
            request.Accept = "application/json";
            request.Timeout = 8000;
            request.ReadWriteTimeout = 8000;
            request.AllowAutoRedirect = false;
            request.ContentLength = bytes.Length;
            using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return new JavaScriptSerializer().Deserialize<BookingReply>(reader.ReadToEnd());
        }

        public class BookingReply
        {
            public bool success { get; set; }
            public string booking_id { get; set; }
            public string seat_number { get; set; }
            public string room_number { get; set; }
        }

        protected void BookButton_Click(object sender, EventArgs e)
        {
            if (!BookingPanel.Visible || DepartureFlights.SelectedItem == null || ReturnFlights.SelectedItem == null || CruiseRooms.SelectedItem == null ||
                !String.Equals(ViewState["ReviewedSelection"] as string, SelectionKey(), StringComparison.Ordinal))
            {
                BookingMessage.Text = "Review your current selections before booking.";
                return;
            }
            string token = ViewState["BookingToken"] as string;
            if (String.IsNullOrEmpty(token) || !String.Equals(token, Session["Member2BookingToken"] as string, StringComparison.Ordinal))
            {
                BookingMessage.Text = "This booking review has expired or was already submitted. Check previous booking results before starting again.";
                BookButton.Enabled = false;
                return;
            }
            bool anyLive = !IsAirlineDemoMode || !IsCruiseDemoMode;
            if (anyLive && !String.Equals(ConfigurationManager.AppSettings["EnableLiveBookings"], "true", StringComparison.OrdinalIgnoreCase))
            {
                BookingMessage.Text = "Live bookings are disabled until EnableLiveBookings is set to true in Web.config.";
                return;
            }
            var names = new[] { Name1, Name2, Name3, Name4, Name5, Name6, Name7, Name8 };
            var dobs = new[] { Dob1, Dob2, Dob3, Dob4, Dob5, Dob6, Dob7, Dob8 };
            var passengerNames = new List<string>();
            var passengerDobs = new List<string>();
            for (int i = 0; i < AdultsCount; i++)
            {
                string name = names[i].Text.Trim();
                DateTime dob;
                if (name.Length == 0 || name.Length > 120 || !DateTime.TryParseExact(dobs[i].Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dob) || dob.Date > StartDateValue.Date.AddYears(-18))
                {
                    BookingMessage.Text = "Enter a valid name and date of birth for adult " + (i + 1) + " (age 18 or older on departure).";
                    return;
                }
                passengerNames.Add(name);
                passengerDobs.Add(dob.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            int roomIndex;
            var roomTypes = ViewState["RoomTypes"] as string[];
            var cruiseNames = ViewState["CruiseNames"] as string[];
            if (!Int32.TryParse(CruiseRooms.SelectedValue, out roomIndex) || roomTypes == null || cruiseNames == null || roomIndex < 0 || roomIndex >= roomTypes.Length || roomIndex >= cruiseNames.Length)
            {
                BookingMessage.Text = "Invalid room selection. Search again.";
                return;
            }
            string airlineEndpoint, cruiseEndpoint;
            try
            {
                airlineEndpoint = GetEndpoint("AirlineBookingUrl", "bookFlight", IsAirlineDemoMode);
                cruiseEndpoint = GetEndpoint("CruiseBookingUrl", "bookCruise", IsCruiseDemoMode);
                foreach (string endpoint in new[] { airlineEndpoint, cruiseEndpoint })
                {
                    var uri = new Uri(endpoint);
                    if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) throw new InvalidOperationException();
                }
            }
            catch (Exception)
            {
                BookingMessage.Text = "Booking endpoints are not configured correctly. No requests were sent.";
                return;
            }
            Session.Remove("Member2BookingToken");
            ViewState["Attempted"] = true;
            BookButton.Enabled = false;
            ReviewButton.Enabled = false;
            var lines = new List<string>();
            string operation = "";
            try
            {
                for (int i = 0; i < AdultsCount; i++)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        operation = "Adult " + (i + 1) + " (" + passengerNames[i] + ") " + (j == 0 ? "departure flight" : "return flight");
                        var reply = PostBooking(airlineEndpoint, new Dictionary<string, string> {
                            { "flight_id", j == 0 ? DepartureFlights.SelectedValue : ReturnFlights.SelectedValue },
                            { "name", passengerNames[i] }, { "dob", passengerDobs[i] }
                        });
                        if (reply == null || !reply.success || String.IsNullOrWhiteSpace(reply.seat_number)) throw new InvalidOperationException();
                        lines.Add(operation + ": seat " + reply.seat_number + Reference(reply));
                    }
                }
                operation = "Cruise room";
                var cruiseData = new Dictionary<string, string> { { "room_type", roomTypes[roomIndex] },
                    { "name", passengerNames[0] }, { "check_in_date", StartDateValue.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) },
                    { "check_out_date", EndDateValue.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) } };
                if (!String.IsNullOrWhiteSpace(cruiseNames[roomIndex])) cruiseData.Add("cruise_name", cruiseNames[roomIndex]);
                var cruiseReply = PostBooking(cruiseEndpoint, cruiseData);
                if (cruiseReply == null || !cruiseReply.success || String.IsNullOrWhiteSpace(cruiseReply.room_number)) throw new InvalidOperationException();
                string cruiseLabel = String.IsNullOrWhiteSpace(cruiseNames[roomIndex]) ? roomTypes[roomIndex] : cruiseNames[roomIndex] + " - " + roomTypes[roomIndex];
                lines.Add("Cruise (" + (IsCruiseDemoMode ? "Demo" : "Live") + "): " + cruiseLabel + ", room " + cruiseReply.room_number + Reference(cruiseReply));

                string header = (IsAirlineDemoMode && IsCruiseDemoMode)
                    ? "SIMULATED booking confirmed — no real reservation."
                    : (!IsAirlineDemoMode && IsCruiseDemoMode)
                        ? "Booking processed: Flight seats persisted in LIVE Airline database; Cruise room confirmed in Demo mode."
                        : (!IsAirlineDemoMode && !IsCruiseDemoMode)
                            ? "Booking confirmed: Flight seats and cruise room persisted in the LIVE Airline and Cruise databases."
                            : "Booking confirmed by the configured live services.";
                BookingMessage.Text = header + "\n" + String.Join("\n", lines);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Booking request failed: " + ex.GetType().Name);
                BookingMessage.Text = ((IsAirlineDemoMode && IsCruiseDemoMode) ? "SIMULATED booking incomplete." : "Booking incomplete or uncertain.") + "\n" + String.Join("\n", lines) +
                    "\nCould not confirm: " + operation + ". Remaining requests were not sent. Check the service before retrying; earlier requests may have succeeded.";
            }
            BookingPanel.Visible = false;
            SelectionMessage.Text = "Booking request processed. See the confirmation details below.";
        }

        private static string Reference(BookingReply reply)
        {
            return String.IsNullOrWhiteSpace(reply.booking_id) ? "" : " (reference " + reply.booking_id + ")";
        }

        private bool LoadSearchCriteria()
        {
            DepartureCountry = (Request.QueryString["departureCountry"] ?? "").Trim();
            DepartureCity = (Request.QueryString["departureCity"] ?? "").Trim();
            DestinationCountry = (Request.QueryString["destinationCountry"] ?? "").Trim();
            DestinationCity = (Request.QueryString["destinationCity"] ?? "").Trim();

            DateTime start;
            DateTime end;
            int adults;
            if (String.IsNullOrWhiteSpace(DepartureCountry) ||
                String.IsNullOrWhiteSpace(DepartureCity) ||
                String.IsNullOrWhiteSpace(DestinationCountry) ||
                String.IsNullOrWhiteSpace(DestinationCity) ||
                !DateTime.TryParseExact(Request.QueryString["startDate"], "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out start) ||
                !DateTime.TryParseExact(Request.QueryString["endDate"], "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out end) ||
                !Int32.TryParse(Request.QueryString["adults"], out adults) ||
                adults < 1 || adults > 8 || start.Date < DateTime.Today || end.Date <= start.Date)
                return false;

            StartDateValue = start;
            EndDateValue = end;
            AdultsCount = adults;
            return true;
        }
    }
}
