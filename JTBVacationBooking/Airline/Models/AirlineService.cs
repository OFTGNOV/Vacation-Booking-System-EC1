using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace JTBVacationBooking.Airline.Models
{
    /// <summary>
    /// Shared ADO.NET + LINQ service layer for Member 3's Airline System.
    /// Powers REST/JSON handlers, ASMX SOAP WebMethods, and the 5-page Airline Admin Portal.
    /// </summary>
    public static class AirlineService
    {
        private static readonly Regex CodePattern = new Regex(@"^[A-Za-z0-9][A-Za-z0-9\-_]{1,29}$", RegexOptions.Compiled);

        public static List<FlightAvailabilityDto> GetAvailableFlights(string country, string city, DateTime date)
        {
            List<FlightAvailabilityDto> results = new List<FlightAvailabilityDto>();
            string cleanCountry = (country ?? string.Empty).Trim();
            string cleanCity = (city ?? string.Empty).Trim();

            if (cleanCountry.Length == 0 || cleanCity.Length == 0)
            {
                return results;
            }

            DateTime dayStart = date.Date;
            DateTime dayEnd = dayStart.AddDays(1);

            const string sql = @"
                SELECT
                    f.FlightId,
                    f.AirplaneId,
                    a.AirlineName,
                    a.Model,
                    f.ArrivalCountry,
                    f.ArrivalCity,
                    f.DepartureDateTime,
                    f.Price,
                    f.Currency,
                    a.SeatCapacity,
                    ISNULL(bk.BookedCount, 0) AS BookedSeats
                FROM dbo.Flights f
                INNER JOIN dbo.Airplanes a ON f.AirplaneId = a.AirplaneId
                LEFT JOIN (
                    SELECT FlightId, COUNT(*) AS BookedCount
                    FROM dbo.FlightBookings
                    WHERE Status = N'Confirmed'
                    GROUP BY FlightId
                ) bk ON f.FlightId = bk.FlightId
                WHERE f.Status = N'Scheduled'
                  AND a.IsActive = 1
                  AND LOWER(LTRIM(RTRIM(f.DepartureCountry))) = LOWER(@Country)
                  AND LOWER(LTRIM(RTRIM(f.DepartureCity))) = LOWER(@City)
                  AND f.DepartureDateTime >= @DayStart
                  AND f.DepartureDateTime < @DayEnd
                  AND ISNULL(bk.BookedCount, 0) < a.SeatCapacity;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Country", SqlDbType.NVarChar, 80).Value = cleanCountry;
                cmd.Parameters.Add("@City", SqlDbType.NVarChar, 80).Value = cleanCity;
                cmd.Parameters.Add("@DayStart", SqlDbType.DateTime).Value = dayStart;
                cmd.Parameters.Add("@DayEnd", SqlDbType.DateTime).Value = dayEnd;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        DateTime depTime = reader.GetDateTime(6);
                        int capacity = reader.GetInt32(9);
                        int booked = reader.GetInt32(10);
                        int available = capacity - booked;

                        results.Add(new FlightAvailabilityDto
                        {
                            flight_id = reader.GetString(0),
                            airplane_id = reader.GetString(1),
                            airline_name = reader.GetString(2),
                            aircraft_model = reader.GetString(3),
                            arrival_country = reader.GetString(4),
                            arrival_city = reader.GetString(5),
                            departure_date_time = depTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                            price = reader.GetDecimal(7),
                            currency = reader.GetString(8),
                            available_seats = available < 0 ? 0 : available
                        });
                    }
                }
            }

            return results
                .OrderBy(f => f.departure_date_time, StringComparer.Ordinal)
                .ThenBy(f => f.price)
                .ToList();
        }

        public static FlightBookingResultDto BookFlight(string flightId, string passengerName, DateTime dob)
        {
            string cleanFlightId = (flightId ?? string.Empty).Trim();
            string cleanName = (passengerName ?? string.Empty).Trim();

            if (cleanFlightId.Length == 0 || cleanFlightId.Length > 30)
            {
                return Fail(400, "A valid flight_id is required.");
            }

            if (cleanName.Length == 0 || cleanName.Length > 120)
            {
                return Fail(400, "Passenger name is required (maximum 120 characters).");
            }

            if (dob.Date < new DateTime(1900, 1, 1) || dob.Date > DateTime.Today)
            {
                return Fail(400, "Enter a valid passenger date of birth.");
            }

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    const string lockFlightSql = @"
                        SELECT
                            f.FlightId,
                            f.AirplaneId,
                            f.DepartureDateTime,
                            f.Status,
                            a.SeatRows,
                            a.SeatsPerRow,
                            a.IsActive
                        FROM dbo.Flights f WITH (UPDLOCK, HOLDLOCK)
                        INNER JOIN dbo.Airplanes a ON f.AirplaneId = a.AirplaneId
                        WHERE f.FlightId = @FlightId;";

                    bool flightFound = false;
                    string dbFlightId = null;
                    string airplaneId = null;
                    DateTime depDateTime = DateTime.MinValue;
                    string status = null;
                    int seatRows = 0;
                    int seatsPerRow = 0;
                    bool airplaneActive = false;

                    using (SqlCommand flightCmd = new SqlCommand(lockFlightSql, conn, tx))
                    {
                        flightCmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = cleanFlightId;
                        using (SqlDataReader reader = flightCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                flightFound = true;
                                dbFlightId = reader.GetString(0);
                                airplaneId = reader.GetString(1);
                                depDateTime = reader.GetDateTime(2);
                                status = reader.GetString(3);
                                seatRows = reader.GetInt32(4);
                                seatsPerRow = reader.GetInt32(5);
                                airplaneActive = reader.GetBoolean(6);
                            }
                        }
                    }

                    if (!flightFound)
                    {
                        tx.Rollback();
                        return Fail(404, "Flight '" + cleanFlightId + "' was not found.");
                    }

                    if (!airplaneActive || !string.Equals(status, "Scheduled", StringComparison.OrdinalIgnoreCase))
                    {
                        tx.Rollback();
                        return Fail(409, "This flight is not currently scheduled for booking.");
                    }

                    if (depDateTime.Date < DateTime.Today)
                    {
                        tx.Rollback();
                        return Fail(400, "Cannot book a flight whose departure date is in the past.");
                    }

                    HashSet<string> takenSeats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    const string takenSql = @"
                        SELECT SeatNumber
                        FROM dbo.FlightBookings WITH (UPDLOCK, HOLDLOCK)
                        WHERE FlightId = @FlightId AND Status = N'Confirmed';";

                    using (SqlCommand takenCmd = new SqlCommand(takenSql, conn, tx))
                    {
                        takenCmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = dbFlightId;
                        using (SqlDataReader reader = takenCmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                takenSeats.Add(reader.GetString(0));
                            }
                        }
                    }

                    string assignedSeat = null;
                    for (int row = 1; row <= seatRows && assignedSeat == null; row++)
                    {
                        for (int col = 0; col < seatsPerRow; col++)
                        {
                            char letter = (char)('A' + col);
                            string candidate = row.ToString(CultureInfo.InvariantCulture) + letter;
                            if (!takenSeats.Contains(candidate))
                            {
                                assignedSeat = candidate;
                                break;
                            }
                        }
                    }

                    if (assignedSeat == null)
                    {
                        tx.Rollback();
                        return Fail(409, "This flight is fully booked; no seats remain available.");
                    }

                    string bookingCode = "AIR-" +
                        DateTime.UtcNow.ToString("yyMMdd", CultureInfo.InvariantCulture) + "-" +
                        Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();

                    const string insertBookingSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        INSERT INTO dbo.FlightBookings
                            (BookingCode, FlightId, PassengerName, PassengerDob, SeatNumber, BookedAt, Status)
                        VALUES
                            (@BookingCode, @FlightId, @PassengerName, @PassengerDob, @SeatNumber, GETDATE(), N'Confirmed');";

                    using (SqlCommand insertCmd = new SqlCommand(insertBookingSql, conn, tx))
                    {
                        insertCmd.Parameters.Add("@BookingCode", SqlDbType.NVarChar, 25).Value = bookingCode;
                        insertCmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = dbFlightId;
                        insertCmd.Parameters.Add("@PassengerName", SqlDbType.NVarChar, 120).Value = cleanName;
                        insertCmd.Parameters.Add("@PassengerDob", SqlDbType.Date).Value = dob.Date;
                        insertCmd.Parameters.Add("@SeatNumber", SqlDbType.NVarChar, 10).Value = assignedSeat;
                        insertCmd.ExecuteNonQuery();
                    }

                    tx.Commit();

                    return new FlightBookingResultDto
                    {
                        HttpStatus = 200,
                        success = true,
                        booking_id = bookingCode,
                        seat_number = assignedSeat,
                        flight_id = dbFlightId,
                        airplane_id = airplaneId,
                        passenger_name = cleanName
                    };
                }
                catch
                {
                    try { tx.Rollback(); } catch { }
                    throw;
                }
            }
        }

        public static AirlineDashboardStats GetDashboardStats()
        {
            AirlineDashboardStats stats = new AirlineDashboardStats();
            const string sql = @"
                SELECT
                    (SELECT COUNT(*) FROM dbo.Airplanes WHERE IsActive = 1) AS ActiveAirplanes,
                    (SELECT COUNT(*) FROM dbo.Airplanes) AS TotalAirplanes,
                    (SELECT COUNT(*) FROM dbo.Flights WHERE Status = N'Scheduled' AND DepartureDateTime >= @Today) AS ScheduledFlights,
                    (SELECT COUNT(*) FROM dbo.Flights WHERE Status = N'Scheduled' AND DepartureDateTime >= @Today AND DepartureDateTime < @Tomorrow) AS FlightsToday,
                    (SELECT COUNT(*) FROM dbo.FlightBookings WHERE Status = N'Confirmed') AS ConfirmedBookings,
                    ISNULL((
                        SELECT SUM(a.SeatCapacity - ISNULL(bk.BookedCount, 0))
                        FROM dbo.Flights f
                        INNER JOIN dbo.Airplanes a ON f.AirplaneId = a.AirplaneId
                        LEFT JOIN (
                            SELECT FlightId, COUNT(*) AS BookedCount
                            FROM dbo.FlightBookings
                            WHERE Status = N'Confirmed'
                            GROUP BY FlightId
                        ) bk ON f.FlightId = bk.FlightId
                        WHERE f.Status = N'Scheduled' AND a.IsActive = 1 AND f.DepartureDateTime >= @Today
                    ), 0) AS TotalAvailableSeats;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                DateTime today = DateTime.Today;
                cmd.Parameters.Add("@Today", SqlDbType.DateTime).Value = today;
                cmd.Parameters.Add("@Tomorrow", SqlDbType.DateTime).Value = today.AddDays(1);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        stats.ActiveAirplanes = reader.GetInt32(0);
                        stats.TotalAirplanes = reader.GetInt32(1);
                        stats.ScheduledFlights = reader.GetInt32(2);
                        stats.FlightsToday = reader.GetInt32(3);
                        stats.ConfirmedBookings = reader.GetInt32(4);
                        stats.TotalAvailableSeats = reader.GetInt32(5);
                    }
                }
            }

            return stats;
        }

        public static List<Airplane> GetAllAirplanes(bool activeOnly)
        {
            List<Airplane> airplanes = new List<Airplane>();
            string sql = @"
                SELECT AirplaneId, AirlineName, Model, SeatRows, SeatsPerRow, SeatCapacity, IsActive, CreatedAt
                FROM dbo.Airplanes" +
                (activeOnly ? " WHERE IsActive = 1" : string.Empty) +
                " ORDER BY AirplaneId ASC;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    airplanes.Add(new Airplane
                    {
                        AirplaneId = reader.GetString(0),
                        AirlineName = reader.GetString(1),
                        Model = reader.GetString(2),
                        SeatRows = reader.GetInt32(3),
                        SeatsPerRow = reader.GetInt32(4),
                        SeatCapacity = reader.GetInt32(5),
                        IsActive = reader.GetBoolean(6),
                        CreatedAt = reader.GetDateTime(7)
                    });
                }
            }

            return airplanes;
        }

        public static Airplane GetAirplaneById(string airplaneId)
        {
            if (string.IsNullOrWhiteSpace(airplaneId))
            {
                return null;
            }

            const string sql = @"
                SELECT AirplaneId, AirlineName, Model, SeatRows, SeatsPerRow, SeatCapacity, IsActive, CreatedAt
                FROM dbo.Airplanes
                WHERE AirplaneId = @AirplaneId;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20).Value = airplaneId.Trim();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new Airplane
                    {
                        AirplaneId = reader.GetString(0),
                        AirlineName = reader.GetString(1),
                        Model = reader.GetString(2),
                        SeatRows = reader.GetInt32(3),
                        SeatsPerRow = reader.GetInt32(4),
                        SeatCapacity = reader.GetInt32(5),
                        IsActive = reader.GetBoolean(6),
                        CreatedAt = reader.GetDateTime(7)
                    };
                }
            }
        }

        public static bool SaveAirplane(Airplane airplane, bool isNew, out string errorMessage)
        {
            errorMessage = null;
            if (airplane == null)
            {
                errorMessage = "Airplane details are required.";
                return false;
            }

            string id = (airplane.AirplaneId ?? string.Empty).Trim().ToUpperInvariant();
            string airline = (airplane.AirlineName ?? string.Empty).Trim();
            string model = (airplane.Model ?? string.Empty).Trim();

            if (!CodePattern.IsMatch(id) || id.Length > 20)
            {
                errorMessage = "Airplane ID must be 2–20 letters, numbers, hyphens, or underscores (e.g. AP-737-07).";
                return false;
            }

            if (airline.Length == 0 || airline.Length > 100)
            {
                errorMessage = "Enter an airline name (up to 100 characters).";
                return false;
            }

            if (model.Length == 0 || model.Length > 80)
            {
                errorMessage = "Enter an aircraft model (up to 80 characters).";
                return false;
            }

            if (airplane.SeatRows < 1 || airplane.SeatRows > 60)
            {
                errorMessage = "Seat rows must be between 1 and 60.";
                return false;
            }

            if (airplane.SeatsPerRow < 1 || airplane.SeatsPerRow > 6)
            {
                errorMessage = "Seats per row must be between 1 and 6 (columns A–F).";
                return false;
            }

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            {
                if (isNew)
                {
                    const string insertSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        IF EXISTS (SELECT 1 FROM dbo.Airplanes WHERE AirplaneId = @AirplaneId)
                            THROW 50001, 'An airplane with that ID already exists.', 1;

                        INSERT INTO dbo.Airplanes (AirplaneId, AirlineName, Model, SeatRows, SeatsPerRow, IsActive)
                        VALUES (@AirplaneId, @AirlineName, @Model, @SeatRows, @SeatsPerRow, @IsActive);";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20).Value = id;
                            cmd.Parameters.Add("@AirlineName", SqlDbType.NVarChar, 100).Value = airline;
                            cmd.Parameters.Add("@Model", SqlDbType.NVarChar, 80).Value = model;
                            cmd.Parameters.Add("@SeatRows", SqlDbType.Int).Value = airplane.SeatRows;
                            cmd.Parameters.Add("@SeatsPerRow", SqlDbType.Int).Value = airplane.SeatsPerRow;
                            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = airplane.IsActive;
                            cmd.ExecuteNonQuery();
                        }
                        return true;
                    }
                    catch (SqlException ex)
                    {
                        errorMessage = ex.Number == 50001 ? ex.Message : "Could not add airplane. Check your inputs and try again.";
                        return false;
                    }
                }
                else
                {
                    const string updateSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        UPDATE dbo.Airplanes
                        SET AirlineName = @AirlineName,
                            Model = @Model,
                            SeatRows = @SeatRows,
                            SeatsPerRow = @SeatsPerRow,
                            IsActive = @IsActive
                        WHERE AirplaneId = @AirplaneId;";

                    using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                    {
                        cmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20).Value = id;
                        cmd.Parameters.Add("@AirlineName", SqlDbType.NVarChar, 100).Value = airline;
                        cmd.Parameters.Add("@Model", SqlDbType.NVarChar, 80).Value = model;
                        cmd.Parameters.Add("@SeatRows", SqlDbType.Int).Value = airplane.SeatRows;
                        cmd.Parameters.Add("@SeatsPerRow", SqlDbType.Int).Value = airplane.SeatsPerRow;
                        cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = airplane.IsActive;
                        int rows = cmd.ExecuteNonQuery();
                        if (rows == 0)
                        {
                            errorMessage = "Airplane was not found.";
                            return false;
                        }
                    }

                    return true;
                }
            }
        }

        public static bool DeleteAirplane(string airplaneId, out string errorMessage)
        {
            errorMessage = null;
            if (string.IsNullOrWhiteSpace(airplaneId))
            {
                errorMessage = "Airplane ID is required.";
                return false;
            }

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            {
                const string checkSql = "SELECT COUNT(*) FROM dbo.Flights WHERE AirplaneId = @AirplaneId;";
                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20).Value = airplaneId.Trim();
                    int flightCount = Convert.ToInt32(checkCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    if (flightCount > 0)
                    {
                        errorMessage = "Cannot delete airplane '" + airplaneId.Trim() + "' because " + flightCount + " scheduled/historical flight(s) reference it. Mark it Inactive instead.";
                        return false;
                    }
                }

                const string deleteSql = "SET QUOTED_IDENTIFIER ON; DELETE FROM dbo.Airplanes WHERE AirplaneId = @AirplaneId;";
                using (SqlCommand delCmd = new SqlCommand(deleteSql, conn))
                {
                    delCmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20).Value = airplaneId.Trim();
                    int affected = delCmd.ExecuteNonQuery();
                    if (affected == 0)
                    {
                        errorMessage = "Airplane was not found.";
                        return false;
                    }
                }
            }

            return true;
        }

        public static List<FlightRecord> GetFlights(string country, string city, DateTime? date, int maxRows)
        {
            List<FlightRecord> list = new List<FlightRecord>();
            string cleanCountry = (country ?? string.Empty).Trim();
            string cleanCity = (city ?? string.Empty).Trim();
            int limit = maxRows > 0 ? maxRows : 100;

            string sql = @"
                SELECT TOP (" + limit.ToString(CultureInfo.InvariantCulture) + @")
                    f.FlightId,
                    f.AirplaneId,
                    a.AirlineName,
                    a.Model,
                    f.DepartureCountry,
                    f.DepartureCity,
                    f.ArrivalCountry,
                    f.ArrivalCity,
                    f.DepartureDateTime,
                    f.Price,
                    f.Currency,
                    f.Status,
                    a.SeatCapacity,
                    ISNULL(bk.BookedCount, 0) AS BookedSeats
                FROM dbo.Flights f
                INNER JOIN dbo.Airplanes a ON f.AirplaneId = a.AirplaneId
                LEFT JOIN (
                    SELECT FlightId, COUNT(*) AS BookedCount
                    FROM dbo.FlightBookings
                    WHERE Status = N'Confirmed'
                    GROUP BY FlightId
                ) bk ON f.FlightId = bk.FlightId
                WHERE (@Country = N'' OR LOWER(f.DepartureCountry) LIKE N'%' + LOWER(@Country) + N'%')
                  AND (@City = N'' OR LOWER(f.DepartureCity) LIKE N'%' + LOWER(@City) + N'%')
                  AND (@HasDate = 0 OR (f.DepartureDateTime >= @DayStart AND f.DepartureDateTime < @DayEnd))
                ORDER BY f.DepartureDateTime ASC, f.FlightId ASC;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Country", SqlDbType.NVarChar, 80).Value = cleanCountry;
                cmd.Parameters.Add("@City", SqlDbType.NVarChar, 80).Value = cleanCity;
                cmd.Parameters.Add("@HasDate", SqlDbType.Bit).Value = date.HasValue;
                DateTime dayStart = date.HasValue ? date.Value.Date : DateTime.Today;
                cmd.Parameters.Add("@DayStart", SqlDbType.DateTime).Value = dayStart;
                cmd.Parameters.Add("@DayEnd", SqlDbType.DateTime).Value = dayStart.AddDays(1);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new FlightRecord
                        {
                            FlightId = reader.GetString(0),
                            AirplaneId = reader.GetString(1),
                            AirlineName = reader.GetString(2),
                            AircraftModel = reader.GetString(3),
                            DepartureCountry = reader.GetString(4),
                            DepartureCity = reader.GetString(5),
                            ArrivalCountry = reader.GetString(6),
                            ArrivalCity = reader.GetString(7),
                            DepartureDateTime = reader.GetDateTime(8),
                            Price = reader.GetDecimal(9),
                            Currency = reader.GetString(10),
                            Status = reader.GetString(11),
                            SeatCapacity = reader.GetInt32(12),
                            BookedSeats = reader.GetInt32(13)
                        });
                    }
                }
            }

            return list;
        }

        public static FlightRecord GetFlightById(string flightId)
        {
            if (string.IsNullOrWhiteSpace(flightId))
            {
                return null;
            }

            const string sql = @"
                SELECT
                    f.FlightId,
                    f.AirplaneId,
                    a.AirlineName,
                    a.Model,
                    f.DepartureCountry,
                    f.DepartureCity,
                    f.ArrivalCountry,
                    f.ArrivalCity,
                    f.DepartureDateTime,
                    f.Price,
                    f.Currency,
                    f.Status,
                    a.SeatCapacity,
                    ISNULL(bk.BookedCount, 0) AS BookedSeats
                FROM dbo.Flights f
                INNER JOIN dbo.Airplanes a ON f.AirplaneId = a.AirplaneId
                LEFT JOIN (
                    SELECT FlightId, COUNT(*) AS BookedCount
                    FROM dbo.FlightBookings
                    WHERE Status = N'Confirmed'
                    GROUP BY FlightId
                ) bk ON f.FlightId = bk.FlightId
                WHERE f.FlightId = @FlightId;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = flightId.Trim();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new FlightRecord
                    {
                        FlightId = reader.GetString(0),
                        AirplaneId = reader.GetString(1),
                        AirlineName = reader.GetString(2),
                        AircraftModel = reader.GetString(3),
                        DepartureCountry = reader.GetString(4),
                        DepartureCity = reader.GetString(5),
                        ArrivalCountry = reader.GetString(6),
                        ArrivalCity = reader.GetString(7),
                        DepartureDateTime = reader.GetDateTime(8),
                        Price = reader.GetDecimal(9),
                        Currency = reader.GetString(10),
                        Status = reader.GetString(11),
                        SeatCapacity = reader.GetInt32(12),
                        BookedSeats = reader.GetInt32(13)
                    };
                }
            }
        }

        public static bool SaveFlight(FlightRecord flight, bool isNew, out string errorMessage)
        {
            errorMessage = null;
            if (flight == null)
            {
                errorMessage = "Flight details are required.";
                return false;
            }

            string id = (flight.FlightId ?? string.Empty).Trim().ToUpperInvariant();
            string airplaneId = (flight.AirplaneId ?? string.Empty).Trim();
            string depCountry = (flight.DepartureCountry ?? string.Empty).Trim();
            string depCity = (flight.DepartureCity ?? string.Empty).Trim();
            string arrCountry = (flight.ArrivalCountry ?? string.Empty).Trim();
            string arrCity = (flight.ArrivalCity ?? string.Empty).Trim();
            string currency = string.IsNullOrWhiteSpace(flight.Currency) ? "USD" : flight.Currency.Trim().ToUpperInvariant();
            string status = string.Equals(flight.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) ? "Cancelled" : "Scheduled";

            if (!CodePattern.IsMatch(id) || id.Length > 30)
            {
                errorMessage = "Flight ID must be 2–30 letters, numbers, hyphens, or underscores (e.g. JM-KIN-20261215-3).";
                return false;
            }

            if (airplaneId.Length == 0)
            {
                errorMessage = "Choose an airplane for this flight.";
                return false;
            }

            if (depCountry.Length == 0 || depCity.Length == 0 || arrCountry.Length == 0 || arrCity.Length == 0)
            {
                errorMessage = "Departure and arrival country/city are all required.";
                return false;
            }

            if (flight.Price < 0m || flight.Price > 99999m)
            {
                errorMessage = "Enter a valid ticket price between 0 and 99,999.";
                return false;
            }

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            {
                if (isNew)
                {
                    const string insertSql = @"
                        IF EXISTS (SELECT 1 FROM dbo.Flights WHERE FlightId = @FlightId)
                            THROW 50002, 'A flight with that Flight ID already exists.', 1;

                        INSERT INTO dbo.Flights
                            (FlightId, AirplaneId, DepartureCountry, DepartureCity, ArrivalCountry, ArrivalCity, DepartureDateTime, Price, Currency, Status)
                        VALUES
                            (@FlightId, @AirplaneId, @DepartureCountry, @DepartureCity, @ArrivalCountry, @ArrivalCity, @DepartureDateTime, @Price, @Currency, @Status);";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            BindFlightParams(cmd, id, airplaneId, depCountry, depCity, arrCountry, arrCity, flight.DepartureDateTime, flight.Price, currency, status);
                            cmd.ExecuteNonQuery();
                        }
                        return true;
                    }
                    catch (SqlException ex)
                    {
                        errorMessage = ex.Number == 50002 ? ex.Message : "Could not create flight. Verify the airplane ID and schedule fields.";
                        return false;
                    }
                }
                else
                {
                    const string updateSql = @"
                        UPDATE dbo.Flights
                        SET AirplaneId = @AirplaneId,
                            DepartureCountry = @DepartureCountry,
                            DepartureCity = @DepartureCity,
                            ArrivalCountry = @ArrivalCountry,
                            ArrivalCity = @ArrivalCity,
                            DepartureDateTime = @DepartureDateTime,
                            Price = @Price,
                            Currency = @Currency,
                            Status = @Status
                        WHERE FlightId = @FlightId;";

                    using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                    {
                        BindFlightParams(cmd, id, airplaneId, depCountry, depCity, arrCountry, arrCity, flight.DepartureDateTime, flight.Price, currency, status);
                        int affected = cmd.ExecuteNonQuery();
                        if (affected == 0)
                        {
                            errorMessage = "Flight was not found.";
                            return false;
                        }
                    }

                    return true;
                }
            }
        }

        private static void BindFlightParams(
            SqlCommand cmd,
            string flightId,
            string airplaneId,
            string depCountry,
            string depCity,
            string arrCountry,
            string arrCity,
            DateTime depTime,
            decimal price,
            string currency,
            string status)
        {
            cmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = flightId;
            cmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20).Value = airplaneId;
            cmd.Parameters.Add("@DepartureCountry", SqlDbType.NVarChar, 80).Value = depCountry;
            cmd.Parameters.Add("@DepartureCity", SqlDbType.NVarChar, 80).Value = depCity;
            cmd.Parameters.Add("@ArrivalCountry", SqlDbType.NVarChar, 80).Value = arrCountry;
            cmd.Parameters.Add("@ArrivalCity", SqlDbType.NVarChar, 80).Value = arrCity;
            cmd.Parameters.Add("@DepartureDateTime", SqlDbType.DateTime).Value = depTime;
            SqlParameter pPrice = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
            pPrice.Precision = 10;
            pPrice.Scale = 2;
            pPrice.Value = price;
            cmd.Parameters.Add("@Currency", SqlDbType.NVarChar, 10).Value = currency;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status;
        }

        public static bool DeleteFlight(string flightId, out string errorMessage)
        {
            errorMessage = null;
            if (string.IsNullOrWhiteSpace(flightId))
            {
                errorMessage = "Flight ID is required.";
                return false;
            }

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            {
                const string countBookingsSql = "SELECT COUNT(*) FROM dbo.FlightBookings WHERE FlightId = @FlightId;";
                using (SqlCommand countCmd = new SqlCommand(countBookingsSql, conn))
                {
                    countCmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = flightId.Trim();
                    int bookingCount = Convert.ToInt32(countCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    if (bookingCount > 0)
                    {
                        errorMessage = "Cannot delete flight '" + flightId.Trim() + "' because it has " + bookingCount + " passenger booking record(s). Set its status to Cancelled instead.";
                        return false;
                    }
                }

                const string deleteSql = "DELETE FROM dbo.Flights WHERE FlightId = @FlightId;";
                using (SqlCommand delCmd = new SqlCommand(deleteSql, conn))
                {
                    delCmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = flightId.Trim();
                    int affected = delCmd.ExecuteNonQuery();
                    if (affected == 0)
                    {
                        errorMessage = "Flight was not found.";
                        return false;
                    }
                }
            }

            return true;
        }

        public static List<FlightBookingRecord> GetBookings(string flightIdFilter, string searchFilter, int maxRows)
        {
            List<FlightBookingRecord> bookings = new List<FlightBookingRecord>();
            string cleanFlight = (flightIdFilter ?? string.Empty).Trim();
            string cleanSearch = (searchFilter ?? string.Empty).Trim();
            int limit = maxRows > 0 ? maxRows : 150;

            string sql = @"
                SELECT TOP (" + limit.ToString(CultureInfo.InvariantCulture) + @")
                    b.BookingSeq,
                    b.BookingCode,
                    b.FlightId,
                    f.AirplaneId,
                    a.AirlineName,
                    f.DepartureCountry,
                    f.DepartureCity,
                    f.ArrivalCountry,
                    f.ArrivalCity,
                    f.DepartureDateTime,
                    b.PassengerName,
                    b.PassengerDob,
                    b.SeatNumber,
                    b.BookedAt,
                    b.Status
                FROM dbo.FlightBookings b
                INNER JOIN dbo.Flights f ON b.FlightId = f.FlightId
                INNER JOIN dbo.Airplanes a ON f.AirplaneId = a.AirplaneId
                WHERE (@FlightId = N'' OR LOWER(b.FlightId) LIKE N'%' + LOWER(@FlightId) + N'%')
                  AND (@Search = N'' OR LOWER(b.PassengerName) LIKE N'%' + LOWER(@Search) + N'%' OR LOWER(b.BookingCode) LIKE N'%' + LOWER(@Search) + N'%')
                ORDER BY b.BookingSeq DESC;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30).Value = cleanFlight;
                cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 120).Value = cleanSearch;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        bookings.Add(new FlightBookingRecord
                        {
                            BookingSeq = reader.GetInt32(0),
                            BookingCode = reader.GetString(1),
                            FlightId = reader.GetString(2),
                            AirplaneId = reader.GetString(3),
                            AirlineName = reader.GetString(4),
                            DepartureCountry = reader.GetString(5),
                            DepartureCity = reader.GetString(6),
                            ArrivalCountry = reader.GetString(7),
                            ArrivalCity = reader.GetString(8),
                            DepartureDateTime = reader.GetDateTime(9),
                            PassengerName = reader.GetString(10),
                            PassengerDob = reader.GetDateTime(11),
                            SeatNumber = reader.GetString(12),
                            BookedAt = reader.GetDateTime(13),
                            Status = reader.GetString(14)
                        });
                    }
                }
            }

            return bookings;
        }

        public static bool CancelBooking(string bookingCode, out string errorMessage)
        {
            errorMessage = null;
            if (string.IsNullOrWhiteSpace(bookingCode))
            {
                errorMessage = "Booking code is required.";
                return false;
            }

            const string sql = @"
                SET QUOTED_IDENTIFIER ON;
                UPDATE dbo.FlightBookings
                SET Status = N'Cancelled'
                WHERE BookingCode = @BookingCode AND Status = N'Confirmed';";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@BookingCode", SqlDbType.NVarChar, 25).Value = bookingCode.Trim();
                int affected = cmd.ExecuteNonQuery();
                if (affected == 0)
                {
                    errorMessage = "Confirmed booking was not found or was already cancelled.";
                    return false;
                }
            }

            return true;
        }

        public static List<RouteHint> GetRouteHints()
        {
            List<RouteHint> routes = new List<RouteHint>();
            const string sql = @"
                SELECT DISTINCT DepartureCountry, DepartureCity
                FROM dbo.Flights
                WHERE Status = N'Scheduled' AND DepartureDateTime >= @Today
                ORDER BY DepartureCountry ASC, DepartureCity ASC;";

            using (SqlConnection conn = AirlineDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Today", SqlDbType.DateTime).Value = DateTime.Today;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        routes.Add(new RouteHint
                        {
                            Country = reader.GetString(0),
                            City = reader.GetString(1)
                        });
                    }
                }
            }

            return routes;
        }

        private static FlightBookingResultDto Fail(int httpStatus, string message)
        {
            return new FlightBookingResultDto
            {
                HttpStatus = httpStatus,
                success = false,
                error = message
            };
        }
    }
}
