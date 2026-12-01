using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Web.Script.Services;
using System.Web.Services;
using JTBVacationBooking.Cruise.Models;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Cruise.Services
{
    /// <summary>
    /// Member 4 Traditional ASP.NET SOAP 1.1 Web Service (.asmx + WSDL).
    /// Shares the same CruiseService transactional layer as the REST/JSON handlers.
    /// </summary>
    [WebService(
        Namespace = "http://jtbvacationbooking.local/cruise",
        Name = "CruiseWebService",
        Description = "JTB Cruise Admin System Web Service — Cruise Room Availability and Room-Assigned Reservations (Member 4).")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [ToolboxItem(false)]
    [ScriptService]
    public class CruiseWebService : WebService
    {
        [WebMethod(
            EnableSession = false,
            Description = "Accepts check_in_date and check_out_date (yyyy-MM-dd) and returns available cruise room types.")]
        public List<CruiseAvailabilityDto> GetAvailableCruiseRooms(string check_in_date, string check_out_date)
        {
            DateTime checkIn;
            DateTime checkOut;
            if (!WebServiceUtility.TryParseIsoDate((check_in_date ?? string.Empty).Trim(), out checkIn) ||
                !WebServiceUtility.TryParseIsoDate((check_out_date ?? string.Empty).Trim(), out checkOut) ||
                checkOut.Date <= checkIn.Date)
            {
                throw new ArgumentException("Valid check_in_date and later check_out_date (yyyy-MM-dd) are required.");
            }

            return CruiseService.GetAvailableRoomTypes(checkIn, checkOut);
        }

        [WebMethod(
            EnableSession = false,
            Description = "Accepts room_type, guest_name, check_in_date, check_out_date and optional cruise_name; creates a booking and assigns a room_number.")]
        public CruiseBookingResultDto BookCruiseRoom(string room_type, string guest_name, string check_in_date, string check_out_date, string cruise_name)
        {
            DateTime checkIn;
            DateTime checkOut;
            if (!WebServiceUtility.TryParseIsoDate((check_in_date ?? string.Empty).Trim(), out checkIn) ||
                !WebServiceUtility.TryParseIsoDate((check_out_date ?? string.Empty).Trim(), out checkOut))
            {
                return new CruiseBookingResultDto
                {
                    success = false,
                    error = "Valid check_in_date and check_out_date in yyyy-MM-dd format are required."
                };
            }

            string cruise = (cruise_name ?? string.Empty).Trim();
            return CruiseService.BookCruiseRoom(room_type, guest_name, checkIn, checkOut, cruise.Length == 0 ? null : cruise);
        }
    }
}
