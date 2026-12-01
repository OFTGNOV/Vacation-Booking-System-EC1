<%@ WebHandler Language="C#" Class="JTBVacationBooking.Cruise.Services.CruiseBooking" %>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web;
using JTBVacationBooking.Cruise.Models;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Cruise.Services
{
    /// <summary>
    /// Member 4 REST/JSON Web Service: Create Cruise Booking &amp; Assign Room Number.
    /// POST /Cruise/Services/CruiseBooking.ashx
    /// JSON body: {"room_type":"Interior","name":"Jane Doe","check_in_date":"2026-12-15","check_out_date":"2026-12-22","cruise_name":"Caribbean Explorer"}
    /// cruise_name is optional; when omitted the first ship with a free cabin of that type is used.
    /// </summary>
    public class CruiseBooking : IHttpHandler
    {
        public bool IsReusable
        {
            get { return true; }
        }

        public void ProcessRequest(HttpContext context)
        {
            WebServiceUtility.ConfigureJsonResponse(context);

            if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                WebServiceUtility.WriteJson(context, 405, new { success = false, error = "HTTP POST is required." });
                return;
            }

            Dictionary<string, string> body;
            string readError;
            if (!WebServiceUtility.TryReadJsonDictionary(context, 8192, out body, out readError))
            {
                WebServiceUtility.WriteJson(context, 400, new { success = false, error = readError });
                return;
            }

            string roomType = WebServiceUtility.GetField(body, "room_type");
            string guestName = WebServiceUtility.GetField(body, "name");
            if (guestName.Length == 0)
            {
                guestName = WebServiceUtility.GetField(body, "guest_name");
            }
            string cruiseName = WebServiceUtility.GetField(body, "cruise_name");
            if (cruiseName.Length == 0)
            {
                cruiseName = WebServiceUtility.GetField(body, "cruise_id");
            }

            DateTime checkIn;
            DateTime checkOut;
            if (!WebServiceUtility.TryParseIsoDate(WebServiceUtility.GetField(body, "check_in_date"), out checkIn) ||
                !WebServiceUtility.TryParseIsoDate(WebServiceUtility.GetField(body, "check_out_date"), out checkOut))
            {
                WebServiceUtility.WriteJson(context, 400, new { success = false, error = "Valid 'check_in_date' and 'check_out_date' in yyyy-MM-dd format are required." });
                return;
            }

            try
            {
                CruiseBookingResultDto result = CruiseService.BookCruiseRoom(roomType, guestName, checkIn, checkOut, cruiseName.Length == 0 ? null : cruiseName);
                int status = result.HttpStatus > 0 ? result.HttpStatus : (result.success ? 200 : 400);
                WebServiceUtility.WriteJson(context, status, result);
            }
            catch (Exception ex)
            {
                Trace.TraceError("CruiseBooking.ProcessRequest failed: {0}", ex.ToString());
                WebServiceUtility.WriteJson(context, 500, new { success = false, error = "Cruise booking service encountered an internal error." });
            }
        }
    }
}
