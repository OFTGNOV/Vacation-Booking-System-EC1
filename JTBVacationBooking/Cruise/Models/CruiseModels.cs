using System;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace JTBVacationBooking.Cruise.Models
{
    [Serializable]
    public class CruiseShip
    {
        public string CruiseId { get; set; }
        public string CruiseName { get; set; }
        public string CruiseLine { get; set; }
        public string DeparturePort { get; set; }
        public string DestinationRegion { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int TotalCabins { get; set; }
        public int ActiveCabins { get; set; }
        public int ConfirmedBookings { get; set; }
    }

    [Serializable]
    public class RoomTypeRecord
    {
        public string RoomTypeId { get; set; }
        public string TypeName { get; set; }
        public string Description { get; set; }
        public int MaxOccupancy { get; set; }
        public decimal DefaultNightlyRate { get; set; }
        public string Currency { get; set; }
        public int CabinCount { get; set; }
    }

    [Serializable]
    public class CruiseRoomRecord
    {
        public int RoomId { get; set; }
        public string CruiseId { get; set; }
        public string CruiseName { get; set; }
        public string RoomTypeId { get; set; }
        public string RoomTypeName { get; set; }
        public string RoomNumber { get; set; }
        public int DeckNumber { get; set; }
        public decimal NightlyRate { get; set; }
        public string Currency { get; set; }
        public bool IsAvailable { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsBookedForDates { get; set; }

        public string AvailabilityStatus
        {
            get
            {
                if (!IsAvailable)
                {
                    return "Maintenance";
                }

                return IsBookedForDates ? "Booked for Dates" : "Available";
            }
        }
    }

    [Serializable]
    public class CruiseBookingRecord
    {
        public int BookingSeq { get; set; }
        public string BookingCode { get; set; }
        public int RoomId { get; set; }
        public string CruiseId { get; set; }
        public string CruiseName { get; set; }
        public string RoomTypeId { get; set; }
        public string RoomTypeName { get; set; }
        public string RoomNumber { get; set; }
        public int DeckNumber { get; set; }
        public string GuestName { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public decimal TotalPrice { get; set; }
        public string Currency { get; set; }
        public DateTime BookedAt { get; set; }
        public string Status { get; set; }

        public int Nights
        {
            get
            {
                int days = (CheckOutDate.Date - CheckInDate.Date).Days;
                return days > 0 ? days : 0;
            }
        }
    }

    [Serializable]
    public class CruiseDashboardStats
    {
        public int ActiveCruises { get; set; }
        public int TotalCruises { get; set; }
        public int AvailableCabins { get; set; }
        public int TotalCabins { get; set; }
        public int ConfirmedBookings { get; set; }
        public int RoomCategories { get; set; }
    }

    /// <summary>
    /// DTO returned by both the REST/JSON availability handler and the ASMX SOAP GetAvailableCruiseRooms WebMethod.
    /// </summary>
    [Serializable]
    public class CruiseAvailabilityDto
    {
        public string cruise_id { get; set; }
        public string cruise_name { get; set; }
        public string cruise_line { get; set; }
        public string departure_port { get; set; }
        public string room_type { get; set; }
        public string room_type_id { get; set; }
        public string description { get; set; }
        public int max_occupancy { get; set; }
        public decimal nightly_rate { get; set; }
        public int nights { get; set; }
        public decimal total_price { get; set; }
        public string currency { get; set; }
        public int available_rooms { get; set; }
    }

    /// <summary>
    /// DTO returned by both the REST/JSON booking handler and the ASMX SOAP BookCruiseRoom WebMethod.
    /// </summary>
    [Serializable]
    public class CruiseBookingResultDto
    {
        public bool success { get; set; }
        public string booking_id { get; set; }
        public string room_number { get; set; }
        public string cruise_id { get; set; }
        public string cruise_name { get; set; }
        public string room_type { get; set; }
        public string guest_name { get; set; }
        public string check_in_date { get; set; }
        public string check_out_date { get; set; }
        public int nights { get; set; }
        public decimal total_price { get; set; }
        public string currency { get; set; }
        public string error { get; set; }

        [ScriptIgnore]
        [XmlIgnore]
        public int HttpStatus { get; set; }
    }
}
