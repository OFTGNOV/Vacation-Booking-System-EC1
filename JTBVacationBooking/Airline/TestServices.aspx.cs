using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;
using System.Xml.Linq;
using JTBVacationBooking.Airline.Models;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Airline
{
    public partial class TestServicesPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                DateTime tomorrow = DateTime.Today.AddDays(1);
                TxtAvailDate.Text = tomorrow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                TxtBookFlightId.Text = "JM-KIN-" + tomorrow.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-1";
            }
        }

        protected void BtnTestAvailability_Click(object sender, EventArgs e)
        {
            string protocol = RblAvailProtocol.SelectedValue;
            string country = TxtAvailCountry.Text.Trim();
            string city = TxtAvailCity.Text.Trim();
            string dateText = TxtAvailDate.Text.Trim();
            string authority = Request.Url.GetLeftPart(UriPartial.Authority);

            PnlAvailResult.Visible = true;
            PnlAvailParsedTable.Visible = false;

            if (string.Equals(protocol, "SOAP", StringComparison.OrdinalIgnoreCase))
            {
                string soapUrl = authority + ResolveUrl("~/Airline/Services/AirlineWebService.asmx");
                string envelope = @"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
               xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
               xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <GetAvailableFlights xmlns=""http://jtbvacationbooking.local/airline"">
      <country>" + SecurityElement.Escape(country) + @"</country>
      <city>" + SecurityElement.Escape(city) + @"</city>
      <date>" + SecurityElement.Escape(dateText) + @"</date>
    </GetAvailableFlights>
  </soap:Body>
</soap:Envelope>";

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(soapUrl, "POST", "text/xml; charset=utf-8", "http://jtbvacationbooking.local/airline/GetAvailableFlights", envelope, out statusCode);
                LitAvailRaw.Text = WebServiceUtility.FormatXmlSafe(rawBody);

                List<FlightAvailabilityDto> parsed = ParseSoapFlights(rawBody);
                LitAvailSummary.Text = "SOAP 1.1 HTTP " + statusCode + " — " + parsed.Count + " flight(s) returned from AirlineWebService.asmx.";
                if (parsed.Count > 0)
                {
                    PnlAvailParsedTable.Visible = true;
                    RptAvailFlights.DataSource = parsed;
                    RptAvailFlights.DataBind();
                }
            }
            else
            {
                string jsonUrl = authority + ResolveUrl("~/Airline/Services/AirlineAvailability.ashx") +
                    "?country=" + HttpUtility.UrlEncode(country) +
                    "&city=" + HttpUtility.UrlEncode(city) +
                    "&date=" + HttpUtility.UrlEncode(dateText);

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(jsonUrl, "GET", null, null, null, out statusCode);
                LitAvailRaw.Text = rawBody;

                if (statusCode == 200)
                {
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    List<FlightAvailabilityDto> parsed = serializer.Deserialize<List<FlightAvailabilityDto>>(rawBody) ?? new List<FlightAvailabilityDto>();
                    LitAvailSummary.Text = "REST/JSON HTTP " + statusCode + " — " + parsed.Count + " flight(s) returned from AirlineAvailability.ashx.";
                    if (parsed.Count > 0)
                    {
                        PnlAvailParsedTable.Visible = true;
                        RptAvailFlights.DataSource = parsed;
                        RptAvailFlights.DataBind();
                    }
                }
                else
                {
                    LitAvailSummary.Text = "REST/JSON HTTP " + statusCode + " — Validation / error response received.";
                }
            }
        }

        protected void RptAvailFlights_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (string.Equals(e.CommandName, "PickFlight", StringComparison.OrdinalIgnoreCase))
            {
                TxtBookFlightId.Text = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            }
        }

        protected void BtnTestBooking_Click(object sender, EventArgs e)
        {
            string protocol = RblBookProtocol.SelectedValue;
            string flightId = TxtBookFlightId.Text.Trim();
            string passengerName = TxtBookPassengerName.Text.Trim();
            string dobText = TxtBookDob.Text.Trim();
            string authority = Request.Url.GetLeftPart(UriPartial.Authority);

            PnlBookResult.Visible = true;

            if (string.Equals(protocol, "SOAP", StringComparison.OrdinalIgnoreCase))
            {
                string soapUrl = authority + ResolveUrl("~/Airline/Services/AirlineWebService.asmx");
                string envelope = @"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
               xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
               xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <BookFlight xmlns=""http://jtbvacationbooking.local/airline"">
      <flight_id>" + SecurityElement.Escape(flightId) + @"</flight_id>
      <passenger_name>" + SecurityElement.Escape(passengerName) + @"</passenger_name>
      <dob>" + SecurityElement.Escape(dobText) + @"</dob>
    </BookFlight>
  </soap:Body>
</soap:Envelope>";

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(soapUrl, "POST", "text/xml; charset=utf-8", "http://jtbvacationbooking.local/airline/BookFlight", envelope, out statusCode);
                LitBookRaw.Text = WebServiceUtility.FormatXmlSafe(rawBody);

                FlightBookingResultDto reply = ParseSoapBooking(rawBody);
                if (reply != null && reply.success)
                {
                    PnlBookBanner.CssClass = "status-banner status-success";
                    LitBookSummary.Text = "SOAP 1.1 HTTP " + statusCode + " — Confirmed! Booking ID: " + reply.booking_id + " · Assigned Seat: " + reply.seat_number + " (Flight " + reply.flight_id + ").";
                }
                else
                {
                    PnlBookBanner.CssClass = "status-banner status-error";
                    string err = reply != null && !string.IsNullOrEmpty(reply.error) ? reply.error : "SOAP fault or booking rejection.";
                    LitBookSummary.Text = "SOAP 1.1 HTTP " + statusCode + " — " + err;
                }
            }
            else
            {
                string jsonUrl = authority + ResolveUrl("~/Airline/Services/AirlineBooking.ashx");
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                string payload = serializer.Serialize(new Dictionary<string, string>
                {
                    { "flight_id", flightId },
                    { "name", passengerName },
                    { "dob", dobText }
                });

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(jsonUrl, "POST", "application/json; charset=utf-8", null, payload, out statusCode);
                LitBookRaw.Text = rawBody;

                try
                {
                    FlightBookingResultDto reply = serializer.Deserialize<FlightBookingResultDto>(rawBody);
                    if (statusCode == 200 && reply != null && reply.success)
                    {
                        PnlBookBanner.CssClass = "status-banner status-success";
                        LitBookSummary.Text = "REST/JSON HTTP 200 — Confirmed! Booking ID: " + reply.booking_id + " · Assigned Seat: " + reply.seat_number + " (Flight " + reply.flight_id + ").";
                    }
                    else
                    {
                        PnlBookBanner.CssClass = "status-banner status-error";
                        LitBookSummary.Text = "REST/JSON HTTP " + statusCode + " — " + (reply != null && !string.IsNullOrEmpty(reply.error) ? reply.error : "Booking rejected.");
                    }
                }
                catch
                {
                    PnlBookBanner.CssClass = "status-banner status-error";
                    LitBookSummary.Text = "REST/JSON HTTP " + statusCode + " — Non-JSON or error response.";
                }
            }
        }

        private static List<FlightAvailabilityDto> ParseSoapFlights(string xml)
        {
            List<FlightAvailabilityDto> list = new List<FlightAvailabilityDto>();
            try
            {
                XDocument doc = XDocument.Parse(xml);
                XNamespace ns = "http://jtbvacationbooking.local/airline";
                foreach (XElement node in doc.Descendants(ns + "FlightAvailabilityDto"))
                {
                    decimal price = 0m;
                    XElement priceEl = node.Element(ns + "price");
                    if (priceEl != null)
                    {
                        decimal.TryParse(priceEl.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out price);
                    }

                    list.Add(new FlightAvailabilityDto
                    {
                        flight_id = WebServiceUtility.GetXmlElementValue(node, ns, "flight_id"),
                        airplane_id = WebServiceUtility.GetXmlElementValue(node, ns, "airplane_id"),
                        departure_date_time = WebServiceUtility.GetXmlElementValue(node, ns, "departure_date_time"),
                        price = price,
                        currency = WebServiceUtility.GetXmlElementValue(node, ns, "currency")
                    });
                }
            }
            catch
            {
            }
            return list;
        }

        private static FlightBookingResultDto ParseSoapBooking(string xml)
        {
            try
            {
                XDocument doc = XDocument.Parse(xml);
                XNamespace ns = "http://jtbvacationbooking.local/airline";
                XElement node = null;
                foreach (XElement candidate in doc.Descendants(ns + "BookFlightResult"))
                {
                    node = candidate;
                    break;
                }
                if (node == null) return null;

                bool ok = false;
                bool.TryParse(WebServiceUtility.GetXmlElementValue(node, ns, "success"), out ok);
                return new FlightBookingResultDto
                {
                    success = ok,
                    booking_id = WebServiceUtility.GetXmlElementValue(node, ns, "booking_id"),
                    seat_number = WebServiceUtility.GetXmlElementValue(node, ns, "seat_number"),
                    flight_id = WebServiceUtility.GetXmlElementValue(node, ns, "flight_id"),
                    airplane_id = WebServiceUtility.GetXmlElementValue(node, ns, "airplane_id"),
                    passenger_name = WebServiceUtility.GetXmlElementValue(node, ns, "passenger_name"),
                    error = WebServiceUtility.GetXmlElementValue(node, ns, "error")
                };
            }
            catch
            {
                return null;
            }
        }
    }
}
