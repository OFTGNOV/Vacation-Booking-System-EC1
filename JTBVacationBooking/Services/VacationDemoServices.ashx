<%@ WebHandler Language="C#" Class="VacationDemoServices" %>
using System;
using System.Globalization;
using System.Web;
using System.Web.Script.Serialization;
using System.Configuration;
using System.IO;
using System.Collections.Generic;
using System.Threading;

// Temporary local testing endpoint. It is not the Airline or Cruise production system.
// Deliberately does not acquire ASP.NET session state: the search page can call it over HTTP.
public class VacationDemoServices : IHttpHandler
{
    private static int demoSequence;
    public bool IsReusable { get { return true; } }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json";
        context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        context.Response.TrySkipIisCustomErrors = true;
        if (!context.Request.IsLocal)
        {
            Write(context, 404, new { error = "Demo service disabled." });
            return;
        }
        string operation = context.Request.QueryString["operation"];
        bool isAirlineOp = operation == "flights" || operation == "bookFlight";
        bool isCruiseOp = operation == "cruises" || operation == "bookCruise";
        string fallbackMode = ConfigurationManager.AppSettings["VacationServiceMode"] ?? "Demo";
        string activeMode = isAirlineOp
            ? (ConfigurationManager.AppSettings["AirlineServiceMode"] ?? fallbackMode)
            : (isCruiseOp ? (ConfigurationManager.AppSettings["CruiseServiceMode"] ?? fallbackMode) : fallbackMode);

        if (!String.Equals(activeMode, "Demo", StringComparison.OrdinalIgnoreCase))
        {
            Write(context, 404, new { error = "Demo service disabled for this provider." });
            return;
        }
        if (operation == "bookFlight" || operation == "bookCruise")
        {
            if (context.Request.HttpMethod != "POST") { Write(context, 405, new { error = "POST required." }); return; }
            ProcessBooking(context, operation);
            return;
        }
        if (context.Request.HttpMethod != "GET")
        {
            Write(context, 405, new { error = "GET required." });
            return;
        }
        DateTime start, end;
        if (operation == "flights")
        {
            string country = (context.Request.QueryString["country"] ?? "").Trim();
            string city = (context.Request.QueryString["city"] ?? "").Trim();
            if (country.Length == 0 || city.Length == 0 || !ReadDate(context, "date", out start))
            {
                Write(context, 400, new { error = "Country, city and date are required." });
                return;
            }
            if (city.Equals("NoFlights", StringComparison.OrdinalIgnoreCase))
            {
                Write(context, 200, new object[0]);
                return;
            }
            string key = start.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            Write(context, 200, new[] {
                new { airplane_id = "DEMO-A01", flight_id = "DEMO-" + key + "-01", departure_date_time = start.AddHours(8).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), price = 320m, currency = "USD" },
                new { airplane_id = "DEMO-A02", flight_id = "DEMO-" + key + "-02", departure_date_time = start.AddHours(14).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), price = 380m, currency = "USD" }
            });
            return;
        }
        if (operation == "cruises")
        {
            if (!ReadDate(context, "check_in_date", out start) || !ReadDate(context, "check_out_date", out end) || end <= start)
            {
                Write(context, 400, new { error = "Valid check-in and check-out dates are required." });
                return;
            }
            Write(context, 200, new[] {
                new { cruise_name = "Caribbean Explorer", room_type = "Interior" },
                new { cruise_name = "Caribbean Explorer", room_type = "Ocean View" },
                new { cruise_name = "Island Voyager", room_type = "Balcony" }
            });
            return;
        }
        Write(context, 400, new { error = "Unknown operation." });
    }

    private static void ProcessBooking(HttpContext context, string operation)
    {
        Dictionary<string, string> data;
        try
        {
            if (context.Request.ContentLength > 8192) throw new InvalidOperationException();
            using (var reader = new StreamReader(context.Request.InputStream))
                data = new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(reader.ReadToEnd());
            if (data == null) throw new InvalidOperationException();
        }
        catch (Exception) { Write(context, 400, new { error = "Invalid JSON." }); return; }
        string name = Field(data, "name");
        if (String.IsNullOrWhiteSpace(name) || name.Length > 120)
        { Write(context, 400, new { error = "Passenger name required." }); return; }
        if (operation == "bookFlight")
        {
            string id = Field(data, "flight_id");
            DateTime dob, flightDate;
            if (id.Length != 16 || !id.StartsWith("DEMO-") || (id.Substring(13) != "-01" && id.Substring(13) != "-02") ||
                !DateTime.TryParseExact(id.Substring(5, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out flightDate) ||
                flightDate < DateTime.Today || !ParseDate(Field(data, "dob"), out dob) || dob > flightDate.AddYears(-18))
            { Write(context, 400, new { error = "Invalid flight or adult birth date." }); return; }
            int number = Interlocked.Increment(ref demoSequence);
            Write(context, 200, new { success = true, booking_id = "DEMO-F-" + Guid.NewGuid().ToString("N").Substring(0, 10), seat_number = "DEMO-S" + number });
            return;
        }
        DateTime start, end;
        string room = Field(data, "room_type");
        string cruise = Field(data, "cruise_name");
        bool valid = (cruise == "Caribbean Explorer" && (room == "Interior" || room == "Ocean View")) || (cruise == "Island Voyager" && room == "Balcony");
        if (!valid || !ParseDate(Field(data, "check_in_date"), out start) || !ParseDate(Field(data, "check_out_date"), out end) || start < DateTime.Today || end <= start)
        { Write(context, 400, new { error = "Invalid cruise room or dates." }); return; }
        int roomNumber = Interlocked.Increment(ref demoSequence);
        Write(context, 200, new { success = true, booking_id = "DEMO-C-" + Guid.NewGuid().ToString("N").Substring(0, 10), room_number = "DEMO-R" + roomNumber });
    }

    private static string Field(Dictionary<string, string> data, string key)
    {
        string value;
        return data.TryGetValue(key, out value) ? (value ?? "").Trim() : "";
    }

    private static bool ParseDate(string value, out DateTime date)
    {
        return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static bool ReadDate(HttpContext context, string key, out DateTime date)
    {
        return DateTime.TryParseExact(context.Request.QueryString[key], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static void Write(HttpContext context, int status, object data)
    {
        context.Response.StatusCode = status;
        context.Response.Write(new JavaScriptSerializer().Serialize(data));
    }
}
