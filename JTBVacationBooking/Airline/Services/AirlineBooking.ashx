<%@ WebHandler Language="C#" Class="JTBVacationBooking.Airline.Services.AirlineBooking" %>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web;
using JTBVacationBooking.Airline.Models;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Airline.Services
{
    /// <summary>
    /// Member 3 REST/JSON Web Service: Create Flight Booking & Assign Seat Number.
    /// Deliberately does NOT implement IRequiresSessionState so loopback calls from SearchResults.aspx never deadlock Session.
    /// POST /Airline/Services/AirlineBooking.ashx
    /// JSON body: {"flight_id":"JM-KIN-20261215-1","name":"Jane Doe","dob":"1998-05-14"}
    /// </summary>
    public class AirlineBooking : IHttpHandler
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

            string flightId = WebServiceUtility.GetField(body, "flight_id");
            string passengerName = WebServiceUtility.GetField(body, "name");
            if (passengerName.Length == 0)
            {
                passengerName = WebServiceUtility.GetField(body, "passenger_name");
            }
            string dobText = WebServiceUtility.GetField(body, "dob");

            DateTime parsedDob;
            if (!WebServiceUtility.TryParseIsoDate(dobText, out parsedDob))
            {
                WebServiceUtility.WriteJson(context, 400, new { success = false, error = "Valid 'dob' in yyyy-MM-dd format is required." });
                return;
            }

            try
            {
                FlightBookingResultDto result = AirlineService.BookFlight(flightId, passengerName, parsedDob);
                int status = result.HttpStatus > 0 ? result.HttpStatus : (result.success ? 200 : 400);
                WebServiceUtility.WriteJson(context, status, result);
            }
            catch (Exception ex)
            {
                Trace.TraceError("AirlineBooking.ProcessRequest failed: {0}", ex.ToString());
                WebServiceUtility.WriteJson(context, 500, new { success = false, error = "Airline booking service encountered an internal error." });
            }
        }
    }
}
