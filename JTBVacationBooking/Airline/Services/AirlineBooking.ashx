<%@ WebHandler Language="C#" Class="JTBVacationBooking.Airline.Services.AirlineBooking" %>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using JTBVacationBooking.Airline.Models;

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
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.TrySkipIisCustomErrors = true;

            if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                WriteJson(context, 405, new { success = false, error = "HTTP POST is required." });
                return;
            }

            if (context.Request.ContentLength > 8192)
            {
                WriteJson(context, 400, new { success = false, error = "Request payload is too large." });
                return;
            }

            Dictionary<string, string> body;
            try
            {
                string rawJson;
                using (StreamReader reader = new StreamReader(context.Request.InputStream))
                {
                    rawJson = reader.ReadToEnd();
                }

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                body = serializer.Deserialize<Dictionary<string, string>>(rawJson);
                if (body == null)
                {
                    WriteJson(context, 400, new { success = false, error = "JSON request body is required." });
                    return;
                }
            }
            catch (Exception)
            {
                WriteJson(context, 400, new { success = false, error = "Malformed JSON request body." });
                return;
            }

            string flightId = GetField(body, "flight_id");
            string passengerName = GetField(body, "name");
            if (passengerName.Length == 0)
            {
                passengerName = GetField(body, "passenger_name");
            }
            string dobText = GetField(body, "dob");

            DateTime parsedDob;
            if (!DateTime.TryParseExact(dobText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDob))
            {
                WriteJson(context, 400, new { success = false, error = "Valid 'dob' in yyyy-MM-dd format is required." });
                return;
            }

            try
            {
                FlightBookingResultDto result = AirlineService.BookFlight(flightId, passengerName, parsedDob);
                int status = result.HttpStatus > 0 ? result.HttpStatus : (result.success ? 200 : 400);
                WriteJson(context, status, result);
            }
            catch (Exception ex)
            {
                Trace.TraceError("AirlineBooking.ProcessRequest failed: {0}", ex.ToString());
                WriteJson(context, 500, new { success = false, error = "Airline booking service encountered an internal error." });
            }
        }

        private static string GetField(Dictionary<string, string> data, string key)
        {
            string val;
            if (data.TryGetValue(key, out val) && val != null)
            {
                return val.Trim();
            }
            return string.Empty;
        }

        private static void WriteJson(HttpContext context, int statusCode, object payload)
        {
            context.Response.StatusCode = statusCode;
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            context.Response.Write(serializer.Serialize(payload));
        }
    }
}
