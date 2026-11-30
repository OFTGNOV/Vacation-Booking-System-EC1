using System;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace JTBVacationBooking.Airline.Models
{
    [Serializable]
    public class Airplane
    {
        public string AirplaneId { get; set; }
        public string AirlineName { get; set; }
        public string Model { get; set; }
        public int SeatRows { get; set; }
        public int SeatsPerRow { get; set; }
        public int SeatCapacity { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    [Serializable]
    public class FlightRecord
    {
        public string FlightId { get; set; }
        public string AirplaneId { get; set; }
        public string AirlineName { get; set; }
        public string AircraftModel { get; set; }
        public string DepartureCountry { get; set; }
        public string DepartureCity { get; set; }
        public string ArrivalCountry { get; set; }
        public string ArrivalCity { get; set; }
        public DateTime DepartureDateTime { get; set; }
        public decimal Price { get; set; }
        public string Currency { get; set; }
        public string Status { get; set; }
        public int SeatCapacity { get; set; }
        public int BookedSeats { get; set; }
        public int AvailableSeats
        {
            get
            {
                int remaining = SeatCapacity - BookedSeats;
                return remaining < 0 ? 0 : remaining;
            }
        }
    }

    [Serializable]
    public class FlightBookingRecord
    {
        public int BookingSeq { get; set; }
        public string BookingCode { get; set; }
        public string FlightId { get; set; }
        public string AirplaneId { get; set; }
        public string AirlineName { get; set; }
        public string DepartureCountry { get; set; }
        public string DepartureCity { get; set; }
        public string ArrivalCountry { get; set; }
        public string ArrivalCity { get; set; }
        public DateTime DepartureDateTime { get; set; }
        public string PassengerName { get; set; }
        public DateTime PassengerDob { get; set; }
        public string SeatNumber { get; set; }
        public DateTime BookedAt { get; set; }
        public string Status { get; set; }
    }

    [Serializable]
    public class AirlineDashboardStats
    {
        public int ActiveAirplanes { get; set; }
        public int TotalAirplanes { get; set; }
        public int ScheduledFlights { get; set; }
        public int FlightsToday { get; set; }
        public int ConfirmedBookings { get; set; }
        public int TotalAvailableSeats { get; set; }
    }

    [Serializable]
    public class RouteHint
    {
        public string Country { get; set; }
        public string City { get; set; }
    }

    /// <summary>
    /// DTO returned by both the REST/JSON availability endpoint and the ASMX SOAP GetAvailableFlights WebMethod.
    /// Field names match Member 2's SearchResults.aspx.cs contract.
    /// </summary>
    [Serializable]
    public class FlightAvailabilityDto
    {
        public string airplane_id { get; set; }
        public string flight_id { get; set; }
        public string departure_date_time { get; set; }
        public decimal price { get; set; }
        public string currency { get; set; }
        public string airline_name { get; set; }
        public string aircraft_model { get; set; }
        public string arrival_country { get; set; }
        public string arrival_city { get; set; }
        public int available_seats { get; set; }
    }

    /// <summary>
    /// DTO returned by both the REST/JSON booking endpoint and the ASMX SOAP BookFlight WebMethod.
    /// Field names match Member 2's BookingReply contract.
    /// </summary>
    [Serializable]
    public class FlightBookingResultDto
    {
        public bool success { get; set; }
        public string booking_id { get; set; }
        public string seat_number { get; set; }
        public string flight_id { get; set; }
        public string airplane_id { get; set; }
        public string passenger_name { get; set; }
        public string error { get; set; }

        [ScriptIgnore]
        [XmlIgnore]
        public int HttpStatus { get; set; }
    }
}
