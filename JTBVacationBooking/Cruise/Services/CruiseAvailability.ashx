<%@ WebHandler Language="C#" Class="JTBVacationBooking.Cruise.Services.CruiseAvailability" %>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web;
using JTBVacationBooking.Cruise.Models;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Cruise.Services
{
    /// <summary>
    /// Member 4 REST/JSON Web Service: Retrieve Available Cruise Room Types.
    /// Session-less so loopback calls from SearchResults.aspx never deadlock Session.
    /// GET /Cruise/Services/CruiseAvailability.ashx?check_in_date=2026-12-15&amp;check_out_date=2026-12-22
    /// </summary>
    public class CruiseAvailability : IHttpHandler
    {
        public bool IsReusable
        {
            get { return true; }
        }

        public void ProcessRequest(HttpContext context)
        {
            WebServiceUtility.ConfigureJsonResponse(context);

            if (!string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                WebServiceUtility.WriteJson(context, 405, new { error = "HTTP GET is required." });
                return;
            }

            DateTime checkIn;
            DateTime checkOut;
            if (!WebServiceUtility.TryParseIsoDate((context.Request.QueryString["check_in_date"] ?? string.Empty).Trim(), out checkIn) ||
                !WebServiceUtility.TryParseIsoDate((context.Request.QueryString["check_out_date"] ?? string.Empty).Trim(), out checkOut))
            {
                WebServiceUtility.WriteJson(context, 400, new { error = "Valid 'check_in_date' and 'check_out_date' (yyyy-MM-dd) query parameters are required." });
                return;
            }

            if (checkOut.Date <= checkIn.Date)
            {
                WebServiceUtility.WriteJson(context, 400, new { error = "'check_out_date' must be after 'check_in_date'." });
                return;
            }

            try
            {
                List<CruiseAvailabilityDto> rooms = CruiseService.GetAvailableRoomTypes(checkIn, checkOut);
                WebServiceUtility.WriteJson(context, 200, rooms);
            }
            catch (Exception ex)
            {
                Trace.TraceError("CruiseAvailability.ProcessRequest failed: {0}", ex.ToString());
                WebServiceUtility.WriteJson(context, 500, new { error = "Cruise availability service encountered an internal error." });
            }
        }
    }
}
