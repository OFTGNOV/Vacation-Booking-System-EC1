using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;
using System.Xml.Linq;
using JTBVacationBooking.Cruise.Models;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Cruise
{
    public partial class TestServicesPage : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                string checkIn = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string checkOut = DateTime.Today.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                TxtAvailCheckIn.Text = checkIn;
                TxtAvailCheckOut.Text = checkOut;
                TxtBookCheckIn.Text = checkIn;
                TxtBookCheckOut.Text = checkOut;
            }
        }

        protected void BtnTestAvailability_Click(object sender, EventArgs e)
        {
            string protocol = RblAvailProtocol.SelectedValue;
            string checkIn = TxtAvailCheckIn.Text.Trim();
            string checkOut = TxtAvailCheckOut.Text.Trim();
            string authority = Request.Url.GetLeftPart(UriPartial.Authority);

            PnlAvailResult.Visible = true;
            PnlAvailParsedTable.Visible = false;

            if (string.Equals(protocol, "SOAP", StringComparison.OrdinalIgnoreCase))
            {
                string soapUrl = authority + ResolveUrl("~/Cruise/Services/CruiseWebService.asmx");
                string envelope = @"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
               xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
               xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <GetAvailableCruiseRooms xmlns=""http://jtbvacationbooking.local/cruise"">
      <check_in_date>" + SecurityElement.Escape(checkIn) + @"</check_in_date>
      <check_out_date>" + SecurityElement.Escape(checkOut) + @"</check_out_date>
    </GetAvailableCruiseRooms>
  </soap:Body>
</soap:Envelope>";

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(
                    soapUrl,
                    "POST",
                    "text/xml; charset=utf-8",
                    "http://jtbvacationbooking.local/cruise/GetAvailableCruiseRooms",
                    envelope,
                    out statusCode);
                LitAvailRaw.Text = WebServiceUtility.FormatXmlSafe(rawBody);

                List<CruiseAvailabilityDto> parsed = ParseSoapAvailability(rawBody);
                LitAvailSummary.Text = "SOAP 1.1 HTTP " + statusCode + " — " + parsed.Count + " room option(s) returned from CruiseWebService.asmx.";
                if (parsed.Count > 0)
                {
                    PnlAvailParsedTable.Visible = true;
                    RptAvailRooms.DataSource = parsed;
                    RptAvailRooms.DataBind();
                }
            }
            else
            {
                string jsonUrl = authority + ResolveUrl("~/Cruise/Services/CruiseAvailability.ashx") +
                    "?check_in_date=" + HttpUtility.UrlEncode(checkIn) +
                    "&check_out_date=" + HttpUtility.UrlEncode(checkOut);

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(jsonUrl, "GET", null, null, null, out statusCode);
                LitAvailRaw.Text = rawBody;

                if (statusCode == 200)
                {
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    List<CruiseAvailabilityDto> parsed = serializer.Deserialize<List<CruiseAvailabilityDto>>(rawBody) ?? new List<CruiseAvailabilityDto>();
                    LitAvailSummary.Text = "REST/JSON HTTP " + statusCode + " — " + parsed.Count + " room option(s) returned from CruiseAvailability.ashx.";
                    if (parsed.Count > 0)
                    {
                        PnlAvailParsedTable.Visible = true;
                        RptAvailRooms.DataSource = parsed;
                        RptAvailRooms.DataBind();
                    }
                }
                else
                {
                    LitAvailSummary.Text = "REST/JSON HTTP " + statusCode + " — Validation / error response received.";
                }
            }
        }

        protected void RptAvailRooms_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "PickRoom", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string arg = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            string[] parts = arg.Split('|');
            if (parts.Length > 0)
            {
                TxtBookRoomType.Text = parts[0];
            }
            if (parts.Length > 1)
            {
                TxtBookCruiseName.Text = parts[1];
            }
            TxtBookCheckIn.Text = TxtAvailCheckIn.Text.Trim();
            TxtBookCheckOut.Text = TxtAvailCheckOut.Text.Trim();
        }

        protected void BtnTestBooking_Click(object sender, EventArgs e)
        {
            string protocol = RblBookProtocol.SelectedValue;
            string roomType = TxtBookRoomType.Text.Trim();
            string cruiseName = TxtBookCruiseName.Text.Trim();
            string guestName = TxtBookGuestName.Text.Trim();
            string checkIn = TxtBookCheckIn.Text.Trim();
            string checkOut = TxtBookCheckOut.Text.Trim();
            string authority = Request.Url.GetLeftPart(UriPartial.Authority);

            PnlBookResult.Visible = true;

            if (string.Equals(protocol, "SOAP", StringComparison.OrdinalIgnoreCase))
            {
                string soapUrl = authority + ResolveUrl("~/Cruise/Services/CruiseWebService.asmx");
                string envelope = @"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
               xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
               xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <BookCruiseRoom xmlns=""http://jtbvacationbooking.local/cruise"">
      <room_type>" + SecurityElement.Escape(roomType) + @"</room_type>
      <guest_name>" + SecurityElement.Escape(guestName) + @"</guest_name>
      <check_in_date>" + SecurityElement.Escape(checkIn) + @"</check_in_date>
      <check_out_date>" + SecurityElement.Escape(checkOut) + @"</check_out_date>
      <cruise_name>" + SecurityElement.Escape(cruiseName) + @"</cruise_name>
    </BookCruiseRoom>
  </soap:Body>
</soap:Envelope>";

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(
                    soapUrl,
                    "POST",
                    "text/xml; charset=utf-8",
                    "http://jtbvacationbooking.local/cruise/BookCruiseRoom",
                    envelope,
                    out statusCode);
                LitBookRaw.Text = WebServiceUtility.FormatXmlSafe(rawBody);

                CruiseBookingResultDto reply = ParseSoapBooking(rawBody);
                if (reply != null && reply.success)
                {
                    PnlBookBanner.CssClass = "status-banner status-success";
                    LitBookSummary.Text = "SOAP 1.1 HTTP " + statusCode + " — Confirmed! Booking ID: " + reply.booking_id +
                        " · Assigned Room: " + reply.room_number + " (" + reply.cruise_name + " — " + reply.room_type + ").";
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
                string jsonUrl = authority + ResolveUrl("~/Cruise/Services/CruiseBooking.ashx");
                Dictionary<string, string> dict = new Dictionary<string, string>
                {
                    { "room_type", roomType },
                    { "name", guestName },
                    { "check_in_date", checkIn },
                    { "check_out_date", checkOut }
                };
                if (cruiseName.Length > 0)
                {
                    dict["cruise_name"] = cruiseName;
                }

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                string payload = serializer.Serialize(dict);

                int statusCode;
                string rawBody = WebServiceUtility.SendHttpRequest(jsonUrl, "POST", "application/json; charset=utf-8", null, payload, out statusCode);
                LitBookRaw.Text = rawBody;

                try
                {
                    CruiseBookingResultDto reply = serializer.Deserialize<CruiseBookingResultDto>(rawBody);
                    if (statusCode == 200 && reply != null && reply.success)
                    {
                        PnlBookBanner.CssClass = "status-banner status-success";
                        LitBookSummary.Text = "REST/JSON HTTP 200 — Confirmed! Booking ID: " + reply.booking_id +
                            " · Assigned Room: " + reply.room_number + " (" + reply.cruise_name + " — " + reply.room_type + ").";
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

        private static List<CruiseAvailabilityDto> ParseSoapAvailability(string xml)
        {
            List<CruiseAvailabilityDto> list = new List<CruiseAvailabilityDto>();
            try
            {
                XDocument doc = XDocument.Parse(xml);
                XNamespace ns = "http://jtbvacationbooking.local/cruise";
                foreach (XElement node in doc.Descendants(ns + "CruiseAvailabilityDto"))
                {
                    decimal nightly = 0m;
                    decimal total = 0m;
                    int open = 0;
                    decimal.TryParse(WebServiceUtility.GetXmlElementValue(node, ns, "nightly_rate"), NumberStyles.Number, CultureInfo.InvariantCulture, out nightly);
                    decimal.TryParse(WebServiceUtility.GetXmlElementValue(node, ns, "total_price"), NumberStyles.Number, CultureInfo.InvariantCulture, out total);
                    int.TryParse(WebServiceUtility.GetXmlElementValue(node, ns, "available_rooms"), NumberStyles.Integer, CultureInfo.InvariantCulture, out open);

                    list.Add(new CruiseAvailabilityDto
                    {
                        cruise_id = WebServiceUtility.GetXmlElementValue(node, ns, "cruise_id"),
                        cruise_name = WebServiceUtility.GetXmlElementValue(node, ns, "cruise_name"),
                        room_type = WebServiceUtility.GetXmlElementValue(node, ns, "room_type"),
                        currency = WebServiceUtility.GetXmlElementValue(node, ns, "currency"),
                        nightly_rate = nightly,
                        total_price = total,
                        available_rooms = open
                    });
                }
            }
            catch
            {
            }
            return list;
        }

        private static CruiseBookingResultDto ParseSoapBooking(string xml)
        {
            try
            {
                XDocument doc = XDocument.Parse(xml);
                XNamespace ns = "http://jtbvacationbooking.local/cruise";
                XElement node = null;
                foreach (XElement candidate in doc.Descendants(ns + "BookCruiseRoomResult"))
                {
                    node = candidate;
                    break;
                }
                if (node == null) return null;

                bool ok = false;
                bool.TryParse(WebServiceUtility.GetXmlElementValue(node, ns, "success"), out ok);
                return new CruiseBookingResultDto
                {
                    success = ok,
                    booking_id = WebServiceUtility.GetXmlElementValue(node, ns, "booking_id"),
                    room_number = WebServiceUtility.GetXmlElementValue(node, ns, "room_number"),
                    cruise_name = WebServiceUtility.GetXmlElementValue(node, ns, "cruise_name"),
                    room_type = WebServiceUtility.GetXmlElementValue(node, ns, "room_type"),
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
