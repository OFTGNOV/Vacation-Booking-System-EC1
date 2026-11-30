using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Web.Script.Services;
using System.Web.Services;
using JTBVacationBooking.Airline.Models;

namespace JTBVacationBooking.Airline.Services
{
    /// <summary>
    /// Member 3 Traditional ASP.NET SOAP Web Service (.asmx + WSDL).
    /// Shares the exact same AirlineService database/transactional layer as the REST/JSON handlers.
    /// </summary>
    [WebService(
        Namespace = "http://jtbvacationbooking.local/airline",
        Name = "AirlineWebService",
        Description = "JTB Airline System Web Service — Flight Availability Search and Seat-Assigned Reservations (Member 3).")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [ToolboxItem(false)]
    [ScriptService]
    public class AirlineWebService : WebService
    {
        [WebMethod(
            EnableSession = false,
            Description = "Accepts departure country, city, and date (yyyy-MM-dd) and returns available flights with airplane_id, flight_id, departure_date_time, and price.")]
        public List<FlightAvailabilityDto> GetAvailableFlights(string country, string city, string date)
        {
            string cleanCountry = (country ?? string.Empty).Trim();
            string cleanCity = (city ?? string.Empty).Trim();
            string cleanDate = (date ?? string.Empty).Trim();

            DateTime parsedDate;
            if (cleanCountry.Length == 0 || cleanCity.Length == 0 ||
                !DateTime.TryParseExact(cleanDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
            {
                throw new ArgumentException("Valid country, city, and date (yyyy-MM-dd) are required.");
            }

            return AirlineService.GetAvailableFlights(cleanCountry, cleanCity, parsedDate);
        }

        [WebMethod(
            EnableSession = false,
            Description = "Accepts flight_id, passenger_name, and dob (yyyy-MM-dd), creates a confirmed booking, and assigns an available seat_number.")]
        public FlightBookingResultDto BookFlight(string flight_id, string passenger_name, string dob)
        {
            DateTime parsedDob;
            if (!DateTime.TryParseExact((dob ?? string.Empty).Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDob))
            {
                return new FlightBookingResultDto
                {
                    success = false,
                    error = "Valid passenger DOB in yyyy-MM-dd format is required."
                };
            }

            return AirlineService.BookFlight(flight_id, passenger_name, parsedDob);
        }
    }
}
