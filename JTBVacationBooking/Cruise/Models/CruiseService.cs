using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using JTBVacationBooking.Models;

namespace JTBVacationBooking.Cruise.Models
{
    /// <summary>
    /// Shared ADO.NET + LINQ service layer for Member 4's Cruise System.
    /// Powers REST/JSON handlers, ASMX SOAP WebMethods, and the 5-page Cruise Admin Portal.
    /// </summary>
    public static class CruiseService
    {
        public static List<CruiseAvailabilityDto> GetAvailableRoomTypes(DateTime checkInDate, DateTime checkOutDate)
        {
            List<CruiseAvailabilityDto> results = new List<CruiseAvailabilityDto>();
            DateTime start = checkInDate.Date;
            DateTime end = checkOutDate.Date;

            if (end <= start)
            {
                return results;
            }

            int nights = (end - start).Days;

            const string sql = @"
                SELECT
                    c.CruiseId,
                    c.CruiseName,
                    c.CruiseLine,
                    c.DeparturePort,
                    rt.RoomTypeId,
                    rt.TypeName,
                    rt.Description,
                    rt.MaxOccupancy,
                    MIN(r.NightlyRate) AS NightlyRate,
                    rt.Currency,
                    COUNT(*) AS AvailableRooms
                FROM dbo.CruiseRooms r
                INNER JOIN dbo.Cruises c ON r.CruiseId = c.CruiseId
                INNER JOIN dbo.RoomTypes rt ON r.RoomTypeId = rt.RoomTypeId
                WHERE c.IsActive = 1
                  AND r.IsAvailable = 1
                  AND NOT EXISTS (
                      SELECT 1
                      FROM dbo.CruiseBookings b
                      WHERE b.RoomId = r.RoomId
                        AND b.Status = N'Confirmed'
                        AND b.CheckInDate < @CheckOutDate
                        AND b.CheckOutDate > @CheckInDate
                  )
                GROUP BY
                    c.CruiseId,
                    c.CruiseName,
                    c.CruiseLine,
                    c.DeparturePort,
                    rt.RoomTypeId,
                    rt.TypeName,
                    rt.Description,
                    rt.MaxOccupancy,
                    rt.Currency;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@CheckInDate", SqlDbType.Date).Value = start;
                cmd.Parameters.Add("@CheckOutDate", SqlDbType.Date).Value = end;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        decimal nightlyRate = reader.GetDecimal(8);
                        decimal totalPrice = Math.Round(nights * nightlyRate, 2, MidpointRounding.AwayFromZero);

                        results.Add(new CruiseAvailabilityDto
                        {
                            cruise_id = reader.GetString(0),
                            cruise_name = reader.GetString(1),
                            cruise_line = reader.GetString(2),
                            departure_port = reader.GetString(3),
                            room_type_id = reader.GetString(4),
                            room_type = reader.GetString(5),
                            description = reader.GetString(6),
                            max_occupancy = reader.GetInt32(7),
                            nightly_rate = nightlyRate,
                            nights = nights,
                            total_price = totalPrice,
                            currency = reader.GetString(9),
                            available_rooms = reader.GetInt32(10)
                        });
                    }
                }
            }

            return results
                .OrderBy(r => r.cruise_name, StringComparer.Ordinal)
                .ThenBy(r => r.nightly_rate)
                .ThenBy(r => r.room_type, StringComparer.Ordinal)
                .ToList();
        }

        public static CruiseBookingResultDto BookCruiseRoom(
            string roomType,
            string guestName,
            DateTime checkInDate,
            DateTime checkOutDate,
            string cruiseName = null)
        {
            string cleanRoomType = (roomType ?? string.Empty).Trim();
            string cleanGuest = (guestName ?? string.Empty).Trim();
            string cleanCruise = (cruiseName ?? string.Empty).Trim();
            DateTime start = checkInDate.Date;
            DateTime end = checkOutDate.Date;

            if (cleanRoomType.Length == 0 || cleanRoomType.Length > 60)
            {
                return Fail(400, "A valid room_type is required.");
            }

            if (cleanGuest.Length == 0 || cleanGuest.Length > 120)
            {
                return Fail(400, "Guest name is required (maximum 120 characters).");
            }

            if (start < DateTime.Today)
            {
                return Fail(400, "Check-in date cannot be in the past.");
            }

            if (end <= start)
            {
                return Fail(400, "Check-out date must be after check-in date.");
            }

            if (cleanCruise.Length > 100)
            {
                return Fail(404, "Cruise ship '" + cleanCruise + "' was not found.");
            }

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    // Step A: Lock & resolve RoomType
                    const string roomTypeSql = @"
                        SELECT TOP 1 RoomTypeId, TypeName, Currency
                        FROM dbo.RoomTypes WITH (UPDLOCK, HOLDLOCK)
                        WHERE LOWER(LTRIM(RTRIM(TypeName))) = LOWER(@RoomType)
                           OR LOWER(LTRIM(RTRIM(RoomTypeId))) = LOWER(@RoomType);";

                    string dbRoomTypeId = null;
                    string dbRoomTypeName = null;
                    string dbCurrency = null;

                    using (SqlCommand rtCmd = new SqlCommand(roomTypeSql, conn, tx))
                    {
                        rtCmd.Parameters.Add("@RoomType", SqlDbType.NVarChar, 60).Value = cleanRoomType;
                        using (SqlDataReader reader = rtCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                dbRoomTypeId = reader.GetString(0);
                                dbRoomTypeName = reader.GetString(1);
                                dbCurrency = reader.GetString(2);
                            }
                        }
                    }

                    if (dbRoomTypeId == null)
                    {
                        tx.Rollback();
                        return Fail(404, "Room type '" + cleanRoomType + "' was not found.");
                    }

                    // Step B: Lock & resolve optional Cruise ship
                    string targetCruiseId = string.Empty;
                    if (cleanCruise.Length > 0)
                    {
                        const string shipSql = @"
                            SELECT TOP 1 CruiseId, CruiseName, IsActive
                            FROM dbo.Cruises WITH (UPDLOCK, HOLDLOCK)
                            WHERE LOWER(LTRIM(RTRIM(CruiseName))) = LOWER(@Cruise)
                               OR LOWER(LTRIM(RTRIM(CruiseId))) = LOWER(@Cruise);";

                        bool shipFound = false;
                        string dbCruiseName = null;
                        bool shipActive = false;

                        using (SqlCommand shipCmd = new SqlCommand(shipSql, conn, tx))
                        {
                            shipCmd.Parameters.Add("@Cruise", SqlDbType.NVarChar, 100).Value = cleanCruise;
                            using (SqlDataReader reader = shipCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    shipFound = true;
                                    targetCruiseId = reader.GetString(0);
                                    dbCruiseName = reader.GetString(1);
                                    shipActive = reader.GetBoolean(2);
                                }
                            }
                        }

                        if (!shipFound)
                        {
                            tx.Rollback();
                            return Fail(404, "Cruise ship '" + cleanCruise + "' was not found.");
                        }

                        if (!shipActive)
                        {
                            tx.Rollback();
                            return Fail(409, "Cruise ship '" + dbCruiseName + "' is not currently active for booking.");
                        }
                    }

                    // Step C: Lock & select lowest-numbered free cabin with half-open overlap guard
                    const string findRoomSql = @"
                        SELECT TOP 1
                            r.RoomId,
                            r.RoomNumber,
                            r.NightlyRate,
                            c.CruiseId,
                            c.CruiseName
                        FROM dbo.CruiseRooms r WITH (UPDLOCK, HOLDLOCK)
                        INNER JOIN dbo.Cruises c WITH (UPDLOCK, HOLDLOCK) ON r.CruiseId = c.CruiseId
                        WHERE r.RoomTypeId = @RoomTypeId
                          AND r.IsAvailable = 1
                          AND c.IsActive = 1
                          AND (@TargetCruiseId = N'' OR r.CruiseId = @TargetCruiseId)
                          AND NOT EXISTS (
                              SELECT 1
                              FROM dbo.CruiseBookings b WITH (UPDLOCK, HOLDLOCK)
                              WHERE b.RoomId = r.RoomId
                                AND b.Status = N'Confirmed'
                                AND b.CheckInDate < @CheckOutDate
                                AND b.CheckOutDate > @CheckInDate
                          )
                        ORDER BY r.CruiseId ASC, r.DeckNumber ASC, LEN(r.RoomNumber) ASC, r.RoomNumber ASC;";

                    bool roomFound = false;
                    int roomId = 0;
                    string roomNumber = null;
                    decimal nightlyRate = 0m;
                    string assignedCruiseId = null;
                    string assignedCruiseName = null;

                    using (SqlCommand roomCmd = new SqlCommand(findRoomSql, conn, tx))
                    {
                        roomCmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = dbRoomTypeId;
                        roomCmd.Parameters.Add("@TargetCruiseId", SqlDbType.NVarChar, 20).Value = targetCruiseId;
                        roomCmd.Parameters.Add("@CheckInDate", SqlDbType.Date).Value = start;
                        roomCmd.Parameters.Add("@CheckOutDate", SqlDbType.Date).Value = end;

                        using (SqlDataReader reader = roomCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                roomFound = true;
                                roomId = reader.GetInt32(0);
                                roomNumber = reader.GetString(1);
                                nightlyRate = reader.GetDecimal(2);
                                assignedCruiseId = reader.GetString(3);
                                assignedCruiseName = reader.GetString(4);
                            }
                        }
                    }

                    if (!roomFound)
                    {
                        tx.Rollback();
                        return Fail(409, "No " + dbRoomTypeName + " cabins are available for the selected dates.");
                    }

                    // Step D: Insert booking & commit
                    int nights = (end - start).Days;
                    decimal totalPrice = Math.Round(nights * nightlyRate, 2, MidpointRounding.AwayFromZero);
                    string bookingCode = WebServiceUtility.GenerateBookingCode("CRU");

                    const string insertSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        INSERT INTO dbo.CruiseBookings
                            (BookingCode, RoomId, GuestName, CheckInDate, CheckOutDate, TotalPrice, BookedAt, Status)
                        VALUES
                            (@BookingCode, @RoomId, @GuestName, @CheckInDate, @CheckOutDate, @TotalPrice, GETDATE(), N'Confirmed');";

                    using (SqlCommand insertCmd = new SqlCommand(insertSql, conn, tx))
                    {
                        insertCmd.Parameters.Add("@BookingCode", SqlDbType.NVarChar, 25).Value = bookingCode;
                        insertCmd.Parameters.Add("@RoomId", SqlDbType.Int).Value = roomId;
                        insertCmd.Parameters.Add("@GuestName", SqlDbType.NVarChar, 120).Value = cleanGuest;
                        insertCmd.Parameters.Add("@CheckInDate", SqlDbType.Date).Value = start;
                        insertCmd.Parameters.Add("@CheckOutDate", SqlDbType.Date).Value = end;

                        SqlParameter totalParam = insertCmd.Parameters.Add("@TotalPrice", SqlDbType.Decimal);
                        totalParam.Precision = 10;
                        totalParam.Scale = 2;
                        totalParam.Value = totalPrice;

                        insertCmd.ExecuteNonQuery();
                    }

                    tx.Commit();

                    return new CruiseBookingResultDto
                    {
                        HttpStatus = 200,
                        success = true,
                        booking_id = bookingCode,
                        room_number = roomNumber,
                        cruise_id = assignedCruiseId,
                        cruise_name = assignedCruiseName,
                        room_type = dbRoomTypeName,
                        guest_name = cleanGuest,
                        check_in_date = start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        check_out_date = end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        nights = nights,
                        total_price = totalPrice,
                        currency = dbCurrency
                    };
                }
                catch
                {
                    try { tx.Rollback(); } catch { }
                    throw;
                }
            }
        }

        public static CruiseDashboardStats GetDashboardStats()
        {
            CruiseDashboardStats stats = new CruiseDashboardStats();
            const string sql = @"
                SELECT
                    (SELECT COUNT(*) FROM dbo.Cruises WHERE IsActive = 1) AS ActiveCruises,
                    (SELECT COUNT(*) FROM dbo.Cruises) AS TotalCruises,
                    (
                        SELECT COUNT(*)
                        FROM dbo.CruiseRooms r
                        INNER JOIN dbo.Cruises c ON r.CruiseId = c.CruiseId
                        WHERE r.IsAvailable = 1 AND c.IsActive = 1
                    ) AS AvailableCabins,
                    (SELECT COUNT(*) FROM dbo.CruiseRooms) AS TotalCabins,
                    (SELECT COUNT(*) FROM dbo.CruiseBookings WHERE Status = N'Confirmed') AS ConfirmedBookings,
                    (SELECT COUNT(*) FROM dbo.RoomTypes) AS RoomCategories;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    stats.ActiveCruises = reader.GetInt32(0);
                    stats.TotalCruises = reader.GetInt32(1);
                    stats.AvailableCabins = reader.GetInt32(2);
                    stats.TotalCabins = reader.GetInt32(3);
                    stats.ConfirmedBookings = reader.GetInt32(4);
                    stats.RoomCategories = reader.GetInt32(5);
                }
            }

            return stats;
        }

        public static List<CruiseShip> GetAllCruises(bool activeOnly)
        {
            List<CruiseShip> ships = new List<CruiseShip>();
            string sql = @"
                SELECT
                    c.CruiseId,
                    c.CruiseName,
                    c.CruiseLine,
                    c.DeparturePort,
                    c.DestinationRegion,
                    c.IsActive,
                    c.CreatedAt,
                    ISNULL(rm.TotalCabins, 0) AS TotalCabins,
                    ISNULL(rm.ActiveCabins, 0) AS ActiveCabins,
                    ISNULL(bk.ConfirmedBookings, 0) AS ConfirmedBookings
                FROM dbo.Cruises c
                LEFT JOIN (
                    SELECT
                        CruiseId,
                        COUNT(*) AS TotalCabins,
                        SUM(CASE WHEN IsAvailable = 1 THEN 1 ELSE 0 END) AS ActiveCabins
                    FROM dbo.CruiseRooms
                    GROUP BY CruiseId
                ) rm ON c.CruiseId = rm.CruiseId
                LEFT JOIN (
                    SELECT
                        r.CruiseId,
                        COUNT(*) AS ConfirmedBookings
                    FROM dbo.CruiseBookings b
                    INNER JOIN dbo.CruiseRooms r ON b.RoomId = r.RoomId
                    WHERE b.Status = N'Confirmed'
                    GROUP BY r.CruiseId
                ) bk ON c.CruiseId = bk.CruiseId" +
                (activeOnly ? " WHERE c.IsActive = 1" : string.Empty) +
                " ORDER BY c.CruiseId ASC;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    ships.Add(new CruiseShip
                    {
                        CruiseId = reader.GetString(0),
                        CruiseName = reader.GetString(1),
                        CruiseLine = reader.GetString(2),
                        DeparturePort = reader.GetString(3),
                        DestinationRegion = reader.GetString(4),
                        IsActive = reader.GetBoolean(5),
                        CreatedAt = reader.GetDateTime(6),
                        TotalCabins = reader.GetInt32(7),
                        ActiveCabins = reader.GetInt32(8),
                        ConfirmedBookings = reader.GetInt32(9)
                    });
                }
            }

            return ships;
        }

        public static CruiseShip GetCruiseById(string cruiseId)
        {
            if (string.IsNullOrWhiteSpace(cruiseId))
            {
                return null;
            }

            const string sql = @"
                SELECT
                    c.CruiseId,
                    c.CruiseName,
                    c.CruiseLine,
                    c.DeparturePort,
                    c.DestinationRegion,
                    c.IsActive,
                    c.CreatedAt,
                    ISNULL(rm.TotalCabins, 0) AS TotalCabins,
                    ISNULL(rm.ActiveCabins, 0) AS ActiveCabins,
                    ISNULL(bk.ConfirmedBookings, 0) AS ConfirmedBookings
                FROM dbo.Cruises c
                LEFT JOIN (
                    SELECT
                        CruiseId,
                        COUNT(*) AS TotalCabins,
                        SUM(CASE WHEN IsAvailable = 1 THEN 1 ELSE 0 END) AS ActiveCabins
                    FROM dbo.CruiseRooms
                    GROUP BY CruiseId
                ) rm ON c.CruiseId = rm.CruiseId
                LEFT JOIN (
                    SELECT
                        r.CruiseId,
                        COUNT(*) AS ConfirmedBookings
                    FROM dbo.CruiseBookings b
                    INNER JOIN dbo.CruiseRooms r ON b.RoomId = r.RoomId
                    WHERE b.Status = N'Confirmed'
                    GROUP BY r.CruiseId
                ) bk ON c.CruiseId = bk.CruiseId
                WHERE c.CruiseId = @CruiseId;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cruiseId.Trim();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new CruiseShip
                    {
                        CruiseId = reader.GetString(0),
                        CruiseName = reader.GetString(1),
                        CruiseLine = reader.GetString(2),
                        DeparturePort = reader.GetString(3),
                        DestinationRegion = reader.GetString(4),
                        IsActive = reader.GetBoolean(5),
                        CreatedAt = reader.GetDateTime(6),
                        TotalCabins = reader.GetInt32(7),
                        ActiveCabins = reader.GetInt32(8),
                        ConfirmedBookings = reader.GetInt32(9)
                    };
                }
            }
        }

        public static bool SaveCruise(CruiseShip ship, bool isNew, out string errorMessage)
        {
            errorMessage = null;
            if (ship == null)
            {
                errorMessage = "Cruise ship details are required.";
                return false;
            }

            string id = (ship.CruiseId ?? string.Empty).Trim().ToUpperInvariant();
            string name = (ship.CruiseName ?? string.Empty).Trim();
            string line = (ship.CruiseLine ?? string.Empty).Trim();
            string port = (ship.DeparturePort ?? string.Empty).Trim();
            string region = (ship.DestinationRegion ?? string.Empty).Trim();

            if (!WebServiceUtility.IsValidCode(id, 20))
            {
                errorMessage = "Cruise ID must be 2–20 letters, numbers, hyphens, or underscores (e.g. CRU-CE-04).";
                return false;
            }

            if (name.Length == 0 || name.Length > 100)
            {
                errorMessage = "Enter a cruise ship name (up to 100 characters).";
                return false;
            }

            if (line.Length == 0 || line.Length > 100)
            {
                errorMessage = "Enter a cruise line (up to 100 characters).";
                return false;
            }

            if (port.Length == 0 || port.Length > 100)
            {
                errorMessage = "Enter a departure port (up to 100 characters).";
                return false;
            }

            if (region.Length == 0 || region.Length > 100)
            {
                errorMessage = "Enter a destination region (up to 100 characters).";
                return false;
            }

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            {
                if (isNew)
                {
                    const string insertSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        IF EXISTS (SELECT 1 FROM dbo.Cruises WHERE CruiseId = @CruiseId)
                            THROW 50001, 'A cruise ship with that ID already exists.', 1;
                        IF EXISTS (SELECT 1 FROM dbo.Cruises WHERE LOWER(LTRIM(RTRIM(CruiseName))) = LOWER(@CruiseName))
                            THROW 50002, 'A cruise ship with that name already exists.', 1;

                        INSERT INTO dbo.Cruises
                            (CruiseId, CruiseName, CruiseLine, DeparturePort, DestinationRegion, IsActive)
                        VALUES
                            (@CruiseId, @CruiseName, @CruiseLine, @DeparturePort, @DestinationRegion, @IsActive);";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = id;
                            cmd.Parameters.Add("@CruiseName", SqlDbType.NVarChar, 100).Value = name;
                            cmd.Parameters.Add("@CruiseLine", SqlDbType.NVarChar, 100).Value = line;
                            cmd.Parameters.Add("@DeparturePort", SqlDbType.NVarChar, 100).Value = port;
                            cmd.Parameters.Add("@DestinationRegion", SqlDbType.NVarChar, 100).Value = region;
                            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = ship.IsActive;
                            cmd.ExecuteNonQuery();
                        }

                        return true;
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number == 50001 || ex.Number == 50002)
                        {
                            errorMessage = ex.Message;
                        }
                        else if (ex.Number == 2627 || ex.Number == 2601)
                        {
                            errorMessage = "A cruise ship with that ID or name already exists.";
                        }
                        else
                        {
                            errorMessage = "Could not add cruise ship. Check your inputs and try again.";
                        }
                        return false;
                    }
                }
                else
                {
                    const string updateSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        IF EXISTS (SELECT 1 FROM dbo.Cruises WHERE LOWER(LTRIM(RTRIM(CruiseName))) = LOWER(@CruiseName) AND CruiseId <> @CruiseId)
                            THROW 50002, 'Another cruise ship already uses that name.', 1;

                        UPDATE dbo.Cruises
                        SET CruiseName = @CruiseName,
                            CruiseLine = @CruiseLine,
                            DeparturePort = @DeparturePort,
                            DestinationRegion = @DestinationRegion,
                            IsActive = @IsActive
                        WHERE CruiseId = @CruiseId;";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = id;
                            cmd.Parameters.Add("@CruiseName", SqlDbType.NVarChar, 100).Value = name;
                            cmd.Parameters.Add("@CruiseLine", SqlDbType.NVarChar, 100).Value = line;
                            cmd.Parameters.Add("@DeparturePort", SqlDbType.NVarChar, 100).Value = port;
                            cmd.Parameters.Add("@DestinationRegion", SqlDbType.NVarChar, 100).Value = region;
                            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = ship.IsActive;
                            int affected = cmd.ExecuteNonQuery();
                            if (affected == 0)
                            {
                                errorMessage = "Cruise ship was not found.";
                                return false;
                            }
                        }

                        return true;
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number == 50002)
                        {
                            errorMessage = ex.Message;
                        }
                        else if (ex.Number == 2627 || ex.Number == 2601)
                        {
                            errorMessage = "Another cruise ship already uses that name.";
                        }
                        else
                        {
                            errorMessage = "Could not update cruise ship. Check your inputs and try again.";
                        }
                        return false;
                    }
                }
            }
        }

        public static bool DeleteCruise(string cruiseId, out string errorMessage)
        {
            errorMessage = null;
            if (string.IsNullOrWhiteSpace(cruiseId))
            {
                errorMessage = "Cruise ID is required.";
                return false;
            }

            string cleanId = cruiseId.Trim();

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            {
                const string checkSql = "SELECT COUNT(*) FROM dbo.CruiseRooms WHERE CruiseId = @CruiseId;";
                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cleanId;
                    int cabinCount = Convert.ToInt32(checkCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    if (cabinCount > 0)
                    {
                        errorMessage = "Cannot delete cruise ship '" + cleanId + "' because " + cabinCount + " cabin(s) are assigned to it. Mark the ship Inactive instead.";
                        return false;
                    }
                }

                const string deleteSql = "SET QUOTED_IDENTIFIER ON; DELETE FROM dbo.Cruises WHERE CruiseId = @CruiseId;";
                using (SqlCommand delCmd = new SqlCommand(deleteSql, conn))
                {
                    delCmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cleanId;
                    int affected = delCmd.ExecuteNonQuery();
                    if (affected == 0)
                    {
                        errorMessage = "Cruise ship was not found.";
                        return false;
                    }
                }
            }

            return true;
        }

        public static List<RoomTypeRecord> GetAllRoomTypes()
        {
            List<RoomTypeRecord> types = new List<RoomTypeRecord>();
            const string sql = @"
                SELECT
                    rt.RoomTypeId,
                    rt.TypeName,
                    rt.Description,
                    rt.MaxOccupancy,
                    rt.DefaultNightlyRate,
                    rt.Currency,
                    ISNULL(rm.CabinCount, 0) AS CabinCount
                FROM dbo.RoomTypes rt
                LEFT JOIN (
                    SELECT RoomTypeId, COUNT(*) AS CabinCount
                    FROM dbo.CruiseRooms
                    GROUP BY RoomTypeId
                ) rm ON rt.RoomTypeId = rm.RoomTypeId
                ORDER BY rt.DefaultNightlyRate ASC, rt.RoomTypeId ASC;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    types.Add(new RoomTypeRecord
                    {
                        RoomTypeId = reader.GetString(0),
                        TypeName = reader.GetString(1),
                        Description = reader.GetString(2),
                        MaxOccupancy = reader.GetInt32(3),
                        DefaultNightlyRate = reader.GetDecimal(4),
                        Currency = reader.GetString(5),
                        CabinCount = reader.GetInt32(6)
                    });
                }
            }

            return types;
        }

        public static RoomTypeRecord GetRoomTypeById(string roomTypeId)
        {
            if (string.IsNullOrWhiteSpace(roomTypeId))
            {
                return null;
            }

            const string sql = @"
                SELECT
                    rt.RoomTypeId,
                    rt.TypeName,
                    rt.Description,
                    rt.MaxOccupancy,
                    rt.DefaultNightlyRate,
                    rt.Currency,
                    ISNULL(rm.CabinCount, 0) AS CabinCount
                FROM dbo.RoomTypes rt
                LEFT JOIN (
                    SELECT RoomTypeId, COUNT(*) AS CabinCount
                    FROM dbo.CruiseRooms
                    GROUP BY RoomTypeId
                ) rm ON rt.RoomTypeId = rm.RoomTypeId
                WHERE rt.RoomTypeId = @RoomTypeId;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = roomTypeId.Trim();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new RoomTypeRecord
                    {
                        RoomTypeId = reader.GetString(0),
                        TypeName = reader.GetString(1),
                        Description = reader.GetString(2),
                        MaxOccupancy = reader.GetInt32(3),
                        DefaultNightlyRate = reader.GetDecimal(4),
                        Currency = reader.GetString(5),
                        CabinCount = reader.GetInt32(6)
                    };
                }
            }
        }

        public static bool SaveRoomType(RoomTypeRecord roomType, bool isNew, out string errorMessage)
        {
            errorMessage = null;
            if (roomType == null)
            {
                errorMessage = "Room type details are required.";
                return false;
            }

            string id = (roomType.RoomTypeId ?? string.Empty).Trim().ToUpperInvariant();
            string typeName = (roomType.TypeName ?? string.Empty).Trim();
            string description = (roomType.Description ?? string.Empty).Trim();
            string currency = string.IsNullOrWhiteSpace(roomType.Currency) ? "USD" : roomType.Currency.Trim().ToUpperInvariant();

            if (!WebServiceUtility.IsValidCode(id, 20))
            {
                errorMessage = "Room Type ID must be 2–20 letters, numbers, hyphens, or underscores (e.g. RT-PEN).";
                return false;
            }

            if (typeName.Length == 0 || typeName.Length > 60)
            {
                errorMessage = "Enter a room type name (up to 60 characters).";
                return false;
            }

            if (description.Length == 0 || description.Length > 240)
            {
                errorMessage = "Enter a room type description (up to 240 characters).";
                return false;
            }

            if (roomType.MaxOccupancy < 1 || roomType.MaxOccupancy > 10)
            {
                errorMessage = "Max occupancy must be between 1 and 10 guests.";
                return false;
            }

            if (roomType.DefaultNightlyRate < 0m || roomType.DefaultNightlyRate > 99999m)
            {
                errorMessage = "Default nightly rate must be between 0 and 99,999.";
                return false;
            }

            if (currency.Length > 10)
            {
                errorMessage = "Currency code must be 10 characters or fewer.";
                return false;
            }

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            {
                if (isNew)
                {
                    const string insertSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        IF EXISTS (SELECT 1 FROM dbo.RoomTypes WHERE RoomTypeId = @RoomTypeId)
                            THROW 50001, 'A room type with that ID already exists.', 1;
                        IF EXISTS (SELECT 1 FROM dbo.RoomTypes WHERE LOWER(LTRIM(RTRIM(TypeName))) = LOWER(@TypeName))
                            THROW 50002, 'A room type with that name already exists.', 1;

                        INSERT INTO dbo.RoomTypes
                            (RoomTypeId, TypeName, Description, MaxOccupancy, DefaultNightlyRate, Currency)
                        VALUES
                            (@RoomTypeId, @TypeName, @Description, @MaxOccupancy, @DefaultNightlyRate, @Currency);";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            BindRoomTypeParams(cmd, id, typeName, description, roomType.MaxOccupancy, roomType.DefaultNightlyRate, currency);
                            cmd.ExecuteNonQuery();
                        }

                        return true;
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number == 50001 || ex.Number == 50002)
                        {
                            errorMessage = ex.Message;
                        }
                        else if (ex.Number == 2627 || ex.Number == 2601)
                        {
                            errorMessage = "A room type with that ID or name already exists.";
                        }
                        else
                        {
                            errorMessage = "Could not add room type. Check your inputs and try again.";
                        }
                        return false;
                    }
                }
                else
                {
                    const string updateSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        IF EXISTS (SELECT 1 FROM dbo.RoomTypes WHERE LOWER(LTRIM(RTRIM(TypeName))) = LOWER(@TypeName) AND RoomTypeId <> @RoomTypeId)
                            THROW 50002, 'Another room type already uses that name.', 1;

                        UPDATE dbo.RoomTypes
                        SET TypeName = @TypeName,
                            Description = @Description,
                            MaxOccupancy = @MaxOccupancy,
                            DefaultNightlyRate = @DefaultNightlyRate,
                            Currency = @Currency
                        WHERE RoomTypeId = @RoomTypeId;";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            BindRoomTypeParams(cmd, id, typeName, description, roomType.MaxOccupancy, roomType.DefaultNightlyRate, currency);
                            int affected = cmd.ExecuteNonQuery();
                            if (affected == 0)
                            {
                                errorMessage = "Room type was not found.";
                                return false;
                            }
                        }

                        return true;
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number == 50002)
                        {
                            errorMessage = ex.Message;
                        }
                        else if (ex.Number == 2627 || ex.Number == 2601)
                        {
                            errorMessage = "Another room type already uses that name.";
                        }
                        else
                        {
                            errorMessage = "Could not update room type. Check your inputs and try again.";
                        }
                        return false;
                    }
                }
            }
        }

        private static void BindRoomTypeParams(
            SqlCommand cmd,
            string roomTypeId,
            string typeName,
            string description,
            int maxOccupancy,
            decimal defaultNightlyRate,
            string currency)
        {
            cmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = roomTypeId;
            cmd.Parameters.Add("@TypeName", SqlDbType.NVarChar, 60).Value = typeName;
            cmd.Parameters.Add("@Description", SqlDbType.NVarChar, 240).Value = description;
            cmd.Parameters.Add("@MaxOccupancy", SqlDbType.Int).Value = maxOccupancy;

            SqlParameter rateParam = cmd.Parameters.Add("@DefaultNightlyRate", SqlDbType.Decimal);
            rateParam.Precision = 10;
            rateParam.Scale = 2;
            rateParam.Value = defaultNightlyRate;

            cmd.Parameters.Add("@Currency", SqlDbType.NVarChar, 10).Value = currency;
        }

        public static bool DeleteRoomType(string roomTypeId, out string errorMessage)
        {
            errorMessage = null;
            if (string.IsNullOrWhiteSpace(roomTypeId))
            {
                errorMessage = "Room type ID is required.";
                return false;
            }

            string cleanId = roomTypeId.Trim();

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            {
                const string checkSql = "SELECT COUNT(*) FROM dbo.CruiseRooms WHERE RoomTypeId = @RoomTypeId;";
                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = cleanId;
                    int cabinCount = Convert.ToInt32(checkCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    if (cabinCount > 0)
                    {
                        errorMessage = "Cannot delete room type '" + cleanId + "' because " + cabinCount + " cabin(s) use this category.";
                        return false;
                    }
                }

                const string deleteSql = "SET QUOTED_IDENTIFIER ON; DELETE FROM dbo.RoomTypes WHERE RoomTypeId = @RoomTypeId;";
                using (SqlCommand delCmd = new SqlCommand(deleteSql, conn))
                {
                    delCmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = cleanId;
                    int affected = delCmd.ExecuteNonQuery();
                    if (affected == 0)
                    {
                        errorMessage = "Room type was not found.";
                        return false;
                    }
                }
            }

            return true;
        }

        public static List<CruiseRoomRecord> GetRooms(string cruiseId, string roomTypeId, DateTime? checkIn, DateTime? checkOut)
        {
            List<CruiseRoomRecord> rooms = new List<CruiseRoomRecord>();
            string cleanCruiseId = (cruiseId ?? string.Empty).Trim();
            string cleanRoomTypeId = (roomTypeId ?? string.Empty).Trim();
            bool hasRange = checkIn.HasValue && checkOut.HasValue && checkOut.Value.Date > checkIn.Value.Date;
            DateTime start = hasRange ? checkIn.Value.Date : DateTime.Today;
            DateTime end = hasRange ? checkOut.Value.Date : DateTime.Today.AddDays(1);

            const string sql = @"
                SELECT
                    r.RoomId,
                    r.CruiseId,
                    c.CruiseName,
                    r.RoomTypeId,
                    rt.TypeName,
                    r.RoomNumber,
                    r.DeckNumber,
                    r.NightlyRate,
                    rt.Currency,
                    r.IsAvailable,
                    r.CreatedAt,
                    CASE
                        WHEN @HasRange = 1 AND EXISTS (
                            SELECT 1
                            FROM dbo.CruiseBookings b
                            WHERE b.RoomId = r.RoomId
                              AND b.Status = N'Confirmed'
                              AND b.CheckInDate < @CheckOutDate
                              AND b.CheckOutDate > @CheckInDate
                        ) THEN CAST(1 AS BIT)
                        ELSE CAST(0 AS BIT)
                    END AS IsBookedForDates
                FROM dbo.CruiseRooms r
                INNER JOIN dbo.Cruises c ON r.CruiseId = c.CruiseId
                INNER JOIN dbo.RoomTypes rt ON r.RoomTypeId = rt.RoomTypeId
                WHERE (@CruiseId = N'' OR r.CruiseId = @CruiseId)
                  AND (@RoomTypeId = N'' OR r.RoomTypeId = @RoomTypeId)
                ORDER BY r.CruiseId ASC, r.DeckNumber ASC, LEN(r.RoomNumber) ASC, r.RoomNumber ASC;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cleanCruiseId;
                cmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = cleanRoomTypeId;
                cmd.Parameters.Add("@HasRange", SqlDbType.Bit).Value = hasRange;
                cmd.Parameters.Add("@CheckInDate", SqlDbType.Date).Value = start;
                cmd.Parameters.Add("@CheckOutDate", SqlDbType.Date).Value = end;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        rooms.Add(new CruiseRoomRecord
                        {
                            RoomId = reader.GetInt32(0),
                            CruiseId = reader.GetString(1),
                            CruiseName = reader.GetString(2),
                            RoomTypeId = reader.GetString(3),
                            RoomTypeName = reader.GetString(4),
                            RoomNumber = reader.GetString(5),
                            DeckNumber = reader.GetInt32(6),
                            NightlyRate = reader.GetDecimal(7),
                            Currency = reader.GetString(8),
                            IsAvailable = reader.GetBoolean(9),
                            CreatedAt = reader.GetDateTime(10),
                            IsBookedForDates = reader.GetBoolean(11)
                        });
                    }
                }
            }

            return rooms;
        }

        public static CruiseRoomRecord GetRoomById(int roomId)
        {
            if (roomId <= 0)
            {
                return null;
            }

            const string sql = @"
                SELECT
                    r.RoomId,
                    r.CruiseId,
                    c.CruiseName,
                    r.RoomTypeId,
                    rt.TypeName,
                    r.RoomNumber,
                    r.DeckNumber,
                    r.NightlyRate,
                    rt.Currency,
                    r.IsAvailable,
                    r.CreatedAt
                FROM dbo.CruiseRooms r
                INNER JOIN dbo.Cruises c ON r.CruiseId = c.CruiseId
                INNER JOIN dbo.RoomTypes rt ON r.RoomTypeId = rt.RoomTypeId
                WHERE r.RoomId = @RoomId;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@RoomId", SqlDbType.Int).Value = roomId;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new CruiseRoomRecord
                    {
                        RoomId = reader.GetInt32(0),
                        CruiseId = reader.GetString(1),
                        CruiseName = reader.GetString(2),
                        RoomTypeId = reader.GetString(3),
                        RoomTypeName = reader.GetString(4),
                        RoomNumber = reader.GetString(5),
                        DeckNumber = reader.GetInt32(6),
                        NightlyRate = reader.GetDecimal(7),
                        Currency = reader.GetString(8),
                        IsAvailable = reader.GetBoolean(9),
                        CreatedAt = reader.GetDateTime(10),
                        IsBookedForDates = false
                    };
                }
            }
        }

        public static bool SaveRoom(CruiseRoomRecord room, bool isNew, out string errorMessage)
        {
            errorMessage = null;
            if (room == null)
            {
                errorMessage = "Cabin details are required.";
                return false;
            }

            string cruiseId = (room.CruiseId ?? string.Empty).Trim().ToUpperInvariant();
            string roomTypeId = (room.RoomTypeId ?? string.Empty).Trim().ToUpperInvariant();
            string roomNumber = (room.RoomNumber ?? string.Empty).Trim();

            if (!WebServiceUtility.IsValidCode(cruiseId, 20))
            {
                errorMessage = "Select a valid cruise ship.";
                return false;
            }

            if (!WebServiceUtility.IsValidCode(roomTypeId, 20))
            {
                errorMessage = "Select a valid room type.";
                return false;
            }

            if (roomNumber.Length == 0 || roomNumber.Length > 15)
            {
                errorMessage = "Room number is required (1–15 characters).";
                return false;
            }

            if (room.DeckNumber < 1 || room.DeckNumber > 20)
            {
                errorMessage = "Deck number must be between 1 and 20.";
                return false;
            }

            if (room.NightlyRate < 0m || room.NightlyRate > 99999m)
            {
                errorMessage = "Nightly rate must be between 0 and 99,999.";
                return false;
            }

            if (!isNew && room.RoomId <= 0)
            {
                errorMessage = "Valid Room ID is required for update.";
                return false;
            }

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            {
                if (!RecordExists(conn, null, "SELECT COUNT(*) FROM dbo.Cruises WHERE CruiseId = @Id;", cruiseId))
                {
                    errorMessage = "Selected cruise ship does not exist.";
                    return false;
                }

                if (!RecordExists(conn, null, "SELECT COUNT(*) FROM dbo.RoomTypes WHERE RoomTypeId = @Id;", roomTypeId))
                {
                    errorMessage = "Selected room type does not exist.";
                    return false;
                }

                if (isNew)
                {
                    const string insertSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        IF EXISTS (SELECT 1 FROM dbo.CruiseRooms WHERE CruiseId = @CruiseId AND LOWER(LTRIM(RTRIM(RoomNumber))) = LOWER(@RoomNumber))
                            THROW 50001, 'A cabin with that room number already exists on this ship.', 1;

                        INSERT INTO dbo.CruiseRooms
                            (CruiseId, RoomTypeId, RoomNumber, DeckNumber, NightlyRate, IsAvailable)
                        VALUES
                            (@CruiseId, @RoomTypeId, @RoomNumber, @DeckNumber, @NightlyRate, @IsAvailable);";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            BindRoomParams(cmd, 0, cruiseId, roomTypeId, roomNumber, room.DeckNumber, room.NightlyRate, room.IsAvailable);
                            cmd.ExecuteNonQuery();
                        }

                        return true;
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number == 50001 || ex.Number == 2627 || ex.Number == 2601)
                        {
                            errorMessage = "A cabin with that room number already exists on this ship.";
                        }
                        else
                        {
                            errorMessage = "Could not add cabin. Check your inputs and try again.";
                        }
                        return false;
                    }
                }
                else
                {
                    const string updateSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        IF EXISTS (SELECT 1 FROM dbo.CruiseRooms WHERE CruiseId = @CruiseId AND LOWER(LTRIM(RTRIM(RoomNumber))) = LOWER(@RoomNumber) AND RoomId <> @RoomId)
                            THROW 50001, 'Another cabin on this ship already uses that room number.', 1;

                        UPDATE dbo.CruiseRooms
                        SET CruiseId = @CruiseId,
                            RoomTypeId = @RoomTypeId,
                            RoomNumber = @RoomNumber,
                            DeckNumber = @DeckNumber,
                            NightlyRate = @NightlyRate,
                            IsAvailable = @IsAvailable
                        WHERE RoomId = @RoomId;";

                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            BindRoomParams(cmd, room.RoomId, cruiseId, roomTypeId, roomNumber, room.DeckNumber, room.NightlyRate, room.IsAvailable);
                            int affected = cmd.ExecuteNonQuery();
                            if (affected == 0)
                            {
                                errorMessage = "Cabin was not found.";
                                return false;
                            }
                        }

                        return true;
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number == 50001 || ex.Number == 2627 || ex.Number == 2601)
                        {
                            errorMessage = "Another cabin on this ship already uses that room number.";
                        }
                        else
                        {
                            errorMessage = "Could not update cabin. Check your inputs and try again.";
                        }
                        return false;
                    }
                }
            }
        }

        private static void BindRoomParams(
            SqlCommand cmd,
            int roomId,
            string cruiseId,
            string roomTypeId,
            string roomNumber,
            int deckNumber,
            decimal nightlyRate,
            bool isAvailable)
        {
            if (roomId > 0)
            {
                cmd.Parameters.Add("@RoomId", SqlDbType.Int).Value = roomId;
            }
            cmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cruiseId;
            cmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = roomTypeId;
            cmd.Parameters.Add("@RoomNumber", SqlDbType.NVarChar, 15).Value = roomNumber;
            cmd.Parameters.Add("@DeckNumber", SqlDbType.Int).Value = deckNumber;

            SqlParameter rateParam = cmd.Parameters.Add("@NightlyRate", SqlDbType.Decimal);
            rateParam.Precision = 10;
            rateParam.Scale = 2;
            rateParam.Value = nightlyRate;

            cmd.Parameters.Add("@IsAvailable", SqlDbType.Bit).Value = isAvailable;
        }

        public static bool BatchCreateRooms(
            string cruiseId,
            string roomTypeId,
            int deckNumber,
            int startNumber,
            int count,
            decimal nightlyRate,
            out int createdCount,
            out string errorMessage)
        {
            createdCount = 0;
            errorMessage = null;

            string cleanCruiseId = (cruiseId ?? string.Empty).Trim().ToUpperInvariant();
            string cleanRoomTypeId = (roomTypeId ?? string.Empty).Trim().ToUpperInvariant();

            if (!WebServiceUtility.IsValidCode(cleanCruiseId, 20))
            {
                errorMessage = "Select a valid cruise ship.";
                return false;
            }

            if (!WebServiceUtility.IsValidCode(cleanRoomTypeId, 20))
            {
                errorMessage = "Select a valid room type.";
                return false;
            }

            if (deckNumber < 1 || deckNumber > 20)
            {
                errorMessage = "Deck number must be between 1 and 20.";
                return false;
            }

            if (startNumber < 1 || startNumber > 9999)
            {
                errorMessage = "Starting room number must be between 1 and 9999.";
                return false;
            }

            if (count < 1 || count > 50)
            {
                errorMessage = "Batch count must be between 1 and 50 cabins.";
                return false;
            }

            if (nightlyRate < 0m || nightlyRate > 99999m)
            {
                errorMessage = "Nightly rate must be between 0 and 99,999.";
                return false;
            }

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    if (!RecordExists(conn, tx, "SELECT COUNT(*) FROM dbo.Cruises WHERE CruiseId = @Id;", cleanCruiseId))
                    {
                        tx.Rollback();
                        errorMessage = "Selected cruise ship does not exist.";
                        return false;
                    }

                    if (!RecordExists(conn, tx, "SELECT COUNT(*) FROM dbo.RoomTypes WHERE RoomTypeId = @Id;", cleanRoomTypeId))
                    {
                        tx.Rollback();
                        errorMessage = "Selected room type does not exist.";
                        return false;
                    }

                    const string checkDupSql = @"
                        SELECT COUNT(*)
                        FROM dbo.CruiseRooms WITH (UPDLOCK, HOLDLOCK)
                        WHERE CruiseId = @CruiseId AND LOWER(LTRIM(RTRIM(RoomNumber))) = LOWER(@RoomNumber);";

                    using (SqlCommand checkCmd = new SqlCommand(checkDupSql, conn, tx))
                    {
                        checkCmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cleanCruiseId;
                        SqlParameter checkRoomParam = checkCmd.Parameters.Add("@RoomNumber", SqlDbType.NVarChar, 15);

                        for (int i = 0; i < count; i++)
                        {
                            string candidate = (startNumber + i).ToString(CultureInfo.InvariantCulture);
                            checkRoomParam.Value = candidate;
                            int existing = Convert.ToInt32(checkCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                            if (existing > 0)
                            {
                                tx.Rollback();
                                errorMessage = "Cabin '" + candidate + "' already exists on ship '" + cleanCruiseId + "'. Batch creation was cancelled with zero changes.";
                                return false;
                            }
                        }
                    }

                    const string insertSql = @"
                        SET QUOTED_IDENTIFIER ON;
                        INSERT INTO dbo.CruiseRooms
                            (CruiseId, RoomTypeId, RoomNumber, DeckNumber, NightlyRate, IsAvailable)
                        VALUES
                            (@CruiseId, @RoomTypeId, @RoomNumber, @DeckNumber, @NightlyRate, 1);";

                    using (SqlCommand insertCmd = new SqlCommand(insertSql, conn, tx))
                    {
                        insertCmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cleanCruiseId;
                        insertCmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = cleanRoomTypeId;
                        SqlParameter roomParam = insertCmd.Parameters.Add("@RoomNumber", SqlDbType.NVarChar, 15);
                        insertCmd.Parameters.Add("@DeckNumber", SqlDbType.Int).Value = deckNumber;

                        SqlParameter rateParam = insertCmd.Parameters.Add("@NightlyRate", SqlDbType.Decimal);
                        rateParam.Precision = 10;
                        rateParam.Scale = 2;
                        rateParam.Value = nightlyRate;

                        for (int i = 0; i < count; i++)
                        {
                            roomParam.Value = (startNumber + i).ToString(CultureInfo.InvariantCulture);
                            insertCmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    createdCount = count;
                    return true;
                }
                catch
                {
                    try { tx.Rollback(); } catch { }
                    throw;
                }
            }
        }

        public static bool ToggleRoomAvailability(int roomId)
        {
            if (roomId <= 0)
            {
                return false;
            }

            const string sql = @"
                SET QUOTED_IDENTIFIER ON;
                UPDATE dbo.CruiseRooms
                SET IsAvailable = CASE WHEN IsAvailable = 1 THEN 0 ELSE 1 END
                WHERE RoomId = @RoomId;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@RoomId", SqlDbType.Int).Value = roomId;
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public static bool DeleteRoom(int roomId, out string errorMessage)
        {
            errorMessage = null;
            if (roomId <= 0)
            {
                errorMessage = "Valid Room ID is required.";
                return false;
            }

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            {
                const string checkSql = "SELECT COUNT(*) FROM dbo.CruiseBookings WHERE RoomId = @RoomId;";
                using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.Add("@RoomId", SqlDbType.Int).Value = roomId;
                    int bookingCount = Convert.ToInt32(checkCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    if (bookingCount > 0)
                    {
                        errorMessage = "Cannot delete this cabin because it has " + bookingCount + " booking record(s). Toggle Maintenance instead.";
                        return false;
                    }
                }

                const string deleteSql = "SET QUOTED_IDENTIFIER ON; DELETE FROM dbo.CruiseRooms WHERE RoomId = @RoomId;";
                using (SqlCommand delCmd = new SqlCommand(deleteSql, conn))
                {
                    delCmd.Parameters.Add("@RoomId", SqlDbType.Int).Value = roomId;
                    int affected = delCmd.ExecuteNonQuery();
                    if (affected == 0)
                    {
                        errorMessage = "Cabin was not found.";
                        return false;
                    }
                }
            }

            return true;
        }

        public static List<CruiseBookingRecord> GetBookings(string cruiseFilter, string roomTypeFilter, string searchText, int maxRows)
        {
            List<CruiseBookingRecord> bookings = new List<CruiseBookingRecord>();
            string cleanCruise = (cruiseFilter ?? string.Empty).Trim();
            string cleanRoomType = (roomTypeFilter ?? string.Empty).Trim();
            string cleanSearch = (searchText ?? string.Empty).Trim();
            int limit = maxRows > 0 ? maxRows : 150;

            string sql = @"
                SELECT TOP (" + limit.ToString(CultureInfo.InvariantCulture) + @")
                    b.BookingSeq,
                    b.BookingCode,
                    b.RoomId,
                    c.CruiseId,
                    c.CruiseName,
                    rt.RoomTypeId,
                    rt.TypeName,
                    r.RoomNumber,
                    r.DeckNumber,
                    b.GuestName,
                    b.CheckInDate,
                    b.CheckOutDate,
                    b.TotalPrice,
                    rt.Currency,
                    b.BookedAt,
                    b.Status
                FROM dbo.CruiseBookings b
                INNER JOIN dbo.CruiseRooms r ON b.RoomId = r.RoomId
                INNER JOIN dbo.Cruises c ON r.CruiseId = c.CruiseId
                INNER JOIN dbo.RoomTypes rt ON r.RoomTypeId = rt.RoomTypeId
                WHERE (@Cruise = N'' OR c.CruiseId = @Cruise OR LOWER(c.CruiseName) LIKE N'%' + LOWER(@Cruise) + N'%')
                  AND (@RoomType = N'' OR rt.RoomTypeId = @RoomType OR LOWER(rt.TypeName) LIKE N'%' + LOWER(@RoomType) + N'%')
                  AND (
                      @Search = N''
                      OR LOWER(b.GuestName) LIKE N'%' + LOWER(@Search) + N'%'
                      OR LOWER(b.BookingCode) LIKE N'%' + LOWER(@Search) + N'%'
                      OR LOWER(r.RoomNumber) LIKE N'%' + LOWER(@Search) + N'%'
                  )
                ORDER BY b.BookingSeq DESC;";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Cruise", SqlDbType.NVarChar, 100).Value = cleanCruise;
                cmd.Parameters.Add("@RoomType", SqlDbType.NVarChar, 60).Value = cleanRoomType;
                cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 120).Value = cleanSearch;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        bookings.Add(new CruiseBookingRecord
                        {
                            BookingSeq = reader.GetInt32(0),
                            BookingCode = reader.GetString(1),
                            RoomId = reader.GetInt32(2),
                            CruiseId = reader.GetString(3),
                            CruiseName = reader.GetString(4),
                            RoomTypeId = reader.GetString(5),
                            RoomTypeName = reader.GetString(6),
                            RoomNumber = reader.GetString(7),
                            DeckNumber = reader.GetInt32(8),
                            GuestName = reader.GetString(9),
                            CheckInDate = reader.GetDateTime(10),
                            CheckOutDate = reader.GetDateTime(11),
                            TotalPrice = reader.GetDecimal(12),
                            Currency = reader.GetString(13),
                            BookedAt = reader.GetDateTime(14),
                            Status = reader.GetString(15)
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
                UPDATE dbo.CruiseBookings
                SET Status = N'Cancelled'
                WHERE BookingCode = @BookingCode AND Status = N'Confirmed';";

            using (SqlConnection conn = CruiseDatabaseHelper.GetOpenConnection())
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

        private static bool RecordExists(SqlConnection conn, SqlTransaction tx, string sql, string id)
        {
            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 20).Value = id;
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
            }
        }

        private static CruiseBookingResultDto Fail(int httpStatus, string message)
        {
            return new CruiseBookingResultDto
            {
                HttpStatus = httpStatus,
                success = false,
                error = message
            };
        }
    }
}
