using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;

namespace JTBVacationBooking.Cruise.Models
{
    /// <summary>
    /// Centralized ADO.NET connectivity and automatic LocalDB initialization
    /// for Member 4's dedicated Cruise System database (App_Data\CruiseSystem.mdf).
    /// </summary>
    public static class CruiseDatabaseHelper
    {
        private const string CatalogName = "CruiseSystem_Local";
        private static readonly object InitLock = new object();
        private static bool _isInitialized = false;

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["CruiseConnection"];
                if (settings != null && !string.IsNullOrEmpty(settings.ConnectionString))
                {
                    return settings.ConnectionString;
                }

                return @"Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=CruiseSystem_Local;Integrated Security=True;Connect Timeout=10";
            }
        }

        public static SqlConnection GetOpenConnection()
        {
            EnsureDatabaseInitialized();
            SqlConnection conn = new SqlConnection(ConnectionString);
            conn.Open();
            return conn;
        }

        public static void EnsureDatabaseInitialized()
        {
            if (_isInitialized)
            {
                return;
            }

            lock (InitLock)
            {
                if (_isInitialized)
                {
                    return;
                }

                try
                {
                    string appDataPath = VacationDatabaseHelper.GetAppDataFolderPath();
                    if (!Directory.Exists(appDataPath))
                    {
                        Directory.CreateDirectory(appDataPath);
                    }

                    if (AppDomain.CurrentDomain.GetData("DataDirectory") == null)
                    {
                        AppDomain.CurrentDomain.SetData("DataDirectory", appDataPath);
                    }

                    string connStr = ConnectionString;
                    if (connStr.IndexOf("(LocalDB)", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string mdfPath = Path.Combine(appDataPath, "CruiseSystem.mdf");
                        string ldfPath = Path.Combine(appDataPath, "CruiseSystem_log.ldf");
                        VacationDatabaseHelper.EnsureLocalDbCatalogOnline(mdfPath, ldfPath, CatalogName, appDataPath);
                    }

                    VacationDatabaseHelper.RunSchemaScript(connStr, "cruise-schema.sql");
                    SeedDefaultCruisesAndRooms(connStr);
                    _isInitialized = true;
                }
                catch (Exception ex)
                {
                    VacationDatabaseHelper.LogDiagnosticError("CruiseDatabaseHelper.EnsureDatabaseInitialized", ex);
                    throw;
                }
            }
        }

        private static void SeedDefaultCruisesAndRooms(string connectionString)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        // 3 Ships
                        SeedCruise(conn, tx, "CRU-CE-01", "Caribbean Explorer", "JTB Ocean Voyages", "Falmouth, Jamaica", "Western Caribbean");
                        SeedCruise(conn, tx, "CRU-IV-02", "Island Voyager", "Royal Antilles Line", "Montego Bay, Jamaica", "Eastern Caribbean");
                        SeedCruise(conn, tx, "CRU-JH-03", "Jamaica Horizon", "Blue Mountain Cruises", "Ocho Rios, Jamaica", "Southern Caribbean");

                        // 4 Room Types
                        SeedRoomType(conn, tx, "RT-INT", "Interior", "Comfortable inside stateroom with twin or queen bedding, private bath, and smart TV.", 2, 145.00m, "USD");
                        SeedRoomType(conn, tx, "RT-OCV", "Ocean View", "Exterior stateroom featuring a panoramic ocean picture window and sitting lounge.", 3, 195.00m, "USD");
                        SeedRoomType(conn, tx, "RT-BAL", "Balcony", "Spacious stateroom with private oceanfront veranda, sofa lounge, and mini-bar.", 4, 265.00m, "USD");
                        SeedRoomType(conn, tx, "RT-SUI", "Suite", "Luxury two-room suite with priority boarding, private balcony, and concierge service.", 4, 410.00m, "USD");

                        // 28 Numbered Cabins across Decks 2-5 (11 + 9 + 8 = 28)
                        // Caribbean Explorer (11 cabins)
                        SeedRoomRange(conn, tx, "CRU-CE-01", "RT-INT", 2, 201, 4, 145.00m);
                        SeedRoomRange(conn, tx, "CRU-CE-01", "RT-OCV", 3, 301, 3, 195.00m);
                        SeedRoomRange(conn, tx, "CRU-CE-01", "RT-BAL", 4, 401, 2, 265.00m);
                        SeedRoomRange(conn, tx, "CRU-CE-01", "RT-SUI", 5, 501, 2, 410.00m);

                        // Island Voyager (9 cabins)
                        SeedRoomRange(conn, tx, "CRU-IV-02", "RT-INT", 2, 201, 2, 145.00m);
                        SeedRoomRange(conn, tx, "CRU-IV-02", "RT-OCV", 3, 301, 2, 195.00m);
                        SeedRoomRange(conn, tx, "CRU-IV-02", "RT-BAL", 4, 401, 3, 265.00m);
                        SeedRoomRange(conn, tx, "CRU-IV-02", "RT-SUI", 5, 501, 2, 410.00m);

                        // Jamaica Horizon (8 cabins)
                        SeedRoomRange(conn, tx, "CRU-JH-03", "RT-INT", 2, 201, 2, 145.00m);
                        SeedRoomRange(conn, tx, "CRU-JH-03", "RT-OCV", 3, 301, 2, 195.00m);
                        SeedRoomRange(conn, tx, "CRU-JH-03", "RT-BAL", 4, 401, 2, 265.00m);
                        SeedRoomRange(conn, tx, "CRU-JH-03", "RT-SUI", 5, 501, 2, 410.00m);

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        private static void SeedCruise(
            SqlConnection conn,
            SqlTransaction tx,
            string cruiseId,
            string cruiseName,
            string cruiseLine,
            string departurePort,
            string destinationRegion)
        {
            const string sql = @"
                SET QUOTED_IDENTIFIER ON;
                IF NOT EXISTS (SELECT 1 FROM dbo.Cruises WHERE CruiseId = @CruiseId)
                BEGIN
                    INSERT INTO dbo.Cruises (CruiseId, CruiseName, CruiseLine, DeparturePort, DestinationRegion, IsActive)
                    VALUES (@CruiseId, @CruiseName, @CruiseLine, @DeparturePort, @DestinationRegion, 1);
                END;";

            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cruiseId;
                cmd.Parameters.Add("@CruiseName", SqlDbType.NVarChar, 100).Value = cruiseName;
                cmd.Parameters.Add("@CruiseLine", SqlDbType.NVarChar, 100).Value = cruiseLine;
                cmd.Parameters.Add("@DeparturePort", SqlDbType.NVarChar, 100).Value = departurePort;
                cmd.Parameters.Add("@DestinationRegion", SqlDbType.NVarChar, 100).Value = destinationRegion;
                cmd.ExecuteNonQuery();
            }
        }

        private static void SeedRoomType(
            SqlConnection conn,
            SqlTransaction tx,
            string roomTypeId,
            string typeName,
            string description,
            int maxOccupancy,
            decimal defaultNightlyRate,
            string currency)
        {
            const string sql = @"
                SET QUOTED_IDENTIFIER ON;
                IF NOT EXISTS (SELECT 1 FROM dbo.RoomTypes WHERE RoomTypeId = @RoomTypeId)
                BEGIN
                    INSERT INTO dbo.RoomTypes (RoomTypeId, TypeName, Description, MaxOccupancy, DefaultNightlyRate, Currency)
                    VALUES (@RoomTypeId, @TypeName, @Description, @MaxOccupancy, @DefaultNightlyRate, @Currency);
                END;";

            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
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
                cmd.ExecuteNonQuery();
            }
        }

        private static void SeedRoomRange(
            SqlConnection conn,
            SqlTransaction tx,
            string cruiseId,
            string roomTypeId,
            int deckNumber,
            int startRoomNum,
            int count,
            decimal nightlyRate)
        {
            const string sql = @"
                SET QUOTED_IDENTIFIER ON;
                IF NOT EXISTS (SELECT 1 FROM dbo.CruiseRooms WHERE CruiseId = @CruiseId AND RoomNumber = @RoomNumber)
                BEGIN
                    INSERT INTO dbo.CruiseRooms (CruiseId, RoomTypeId, RoomNumber, DeckNumber, NightlyRate, IsAvailable)
                    VALUES (@CruiseId, @RoomTypeId, @RoomNumber, @DeckNumber, @NightlyRate, 1);
                END;";

            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add("@CruiseId", SqlDbType.NVarChar, 20).Value = cruiseId;
                cmd.Parameters.Add("@RoomTypeId", SqlDbType.NVarChar, 20).Value = roomTypeId;
                SqlParameter roomNumberParam = cmd.Parameters.Add("@RoomNumber", SqlDbType.NVarChar, 15);
                cmd.Parameters.Add("@DeckNumber", SqlDbType.Int).Value = deckNumber;

                SqlParameter rateParam = cmd.Parameters.Add("@NightlyRate", SqlDbType.Decimal);
                rateParam.Precision = 10;
                rateParam.Scale = 2;
                rateParam.Value = nightlyRate;

                for (int i = 0; i < count; i++)
                {
                    roomNumberParam.Value = (startRoomNum + i).ToString(CultureInfo.InvariantCulture);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
