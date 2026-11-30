<%@ WebHandler Language="C#" Class="JTBVacationBooking.Airline.Services.AirlineAvailability" %>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Web;
using System.Web.Script.Serialization;
using JTBVacationBooking.Airline.Models;

namespace JTBVacationBooking.Airline.Services
{
    /// <summary>
    /// Member 3 REST/JSON Web Service: Retrieve Available Flights.
    /// Deliberately does NOT implement IRequiresSessionState so loopback calls from SearchResults.aspx never deadlock Session.
    /// GET /Airline/Services/AirlineAvailability.ashx?country=Jamaica&city=Kingston&date=2026-12-15
    /// </summary>
    public class AirlineAvailability : IHttpHandler
    {
        public bool IsReusable
        {
            get { return true; }
        }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.TrySkipIisCustomErrors = true;

            if (!string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                WriteJson(context, 405, new { error = "HTTP GET is required." });
                return;
            }

            string country = (context.Request.QueryString["country"] ?? string.Empty).Trim();
            string city = (context.Request.QueryString["city"] ?? string.Empty).Trim();
            string dateText = (context.Request.QueryString["date"] ?? string.Empty).Trim();

            DateTime parsedDate;
            if (country.Length == 0 || country.Length > 80 ||
                city.Length == 0 || city.Length > 80 ||
                !DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
            {
                WriteJson(context, 400, new { error = "Valid 'country', 'city', and 'date' (yyyy-MM-dd) query parameters are required." });
                return;
            }

            try
            {
                List<FlightAvailabilityDto> flights = AirlineService.GetAvailableFlights(country, city, parsedDate);
                WriteJson(context, 200, flights);
            }
            catch (Exception ex)
            {
                Trace.TraceError("AirlineAvailability.ProcessRequest failed: {0}", ex.ToString());
                WriteJson(context, 500, new { error = "Airline availability service encountered an internal error." });
            }
        }

        private static void WriteJson(HttpContext context, int statusCode, object payload)
        {
            context.Response.StatusCode = statusCode;
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            context.Response.Write(serializer.Serialize(payload));
        }
    }
}
