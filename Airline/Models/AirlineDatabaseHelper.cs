using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Hosting;

namespace JTBVacationBooking.Airline.Models
{
    /// <summary>
    /// Centralized ADO.NET connectivity and automatic LocalDB initialization
    /// for Member 3's dedicated Airline System database (App_Data\AirlineSystem.mdf).
    /// </summary>
    public static class AirlineDatabaseHelper
    {
        private static readonly object InitLock = new object();
        private static bool _isInitialized = false;
        private static DateTime _lastScheduleTopUpDate = DateTime.MinValue;

        private sealed class SeedRouteTemplate
        {
            public string Prefix;
            public string DepartureCountry;
            public string DepartureCity;
            public string MorningArrivalCountry;
            public string MorningArrivalCity;
            public string MorningAirplaneId;
            public int MorningHour;
            public int MorningMinute;
            public decimal MorningPrice;
            public string AfternoonArrivalCountry;
            public string AfternoonArrivalCity;
            public string AfternoonAirplaneId;
            public int AfternoonHour;
            public int AfternoonMinute;
            public decimal AfternoonPrice;
        }

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["AirlineConnection"];
                if (settings != null && !string.IsNullOrEmpty(settings.ConnectionString))
                {
                    return settings.ConnectionString;
                }

                return @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\AirlineSystem.mdf;Integrated Security=True;Connect Timeout=30";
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
            if (_isInitialized && _lastScheduleTopUpDate == DateTime.Today)
            {
                return;
            }

            lock (InitLock)
            {
                if (_isInitialized && _lastScheduleTopUpDate == DateTime.Today)
                {
                    return;
                }

                try
                {
                    string appDataPath = GetAppDataFolderPath();
                    if (!Directory.Exists(appDataPath))
                    {
                        Directory.CreateDirectory(appDataPath);
                    }

                    if (AppDomain.CurrentDomain.GetData("DataDirectory") == null)
                    {
                        AppDomain.CurrentDomain.SetData("DataDirectory", appDataPath);
                    }

                    string connStr = ConnectionString;
                    if (connStr.IndexOf("AttachDbFilename=", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string mdfPath = Path.Combine(appDataPath, "AirlineSystem.mdf");
                        string ldfPath = Path.Combine(appDataPath, "AirlineSystem_log.ldf");

                        if (!File.Exists(mdfPath))
                        {
                            CreateLocalDbFile(mdfPath, ldfPath, "AirlineSystemDB_Init");
                        }
                    }

                    if (!_isInitialized)
                    {
                        RunSchemaScript(appDataPath);
                        SeedDefaultAirplanes();
                    }

                    EnsureRollingFlightSchedule(30);
                    _lastScheduleTopUpDate = DateTime.Today;
                    _isInitialized = true;
                }
                catch (Exception ex)
                {
                    Trace.TraceError("AirlineDatabaseHelper.EnsureDatabaseInitialized failed: {0}", ex.ToString());
                    throw;
                }
            }
        }

        private static string GetAppDataFolderPath()
        {
            if (HostingEnvironment.IsHosted)
            {
                string mapped = HostingEnvironment.MapPath("~/App_Data");
                if (!string.IsNullOrEmpty(mapped))
                {
                    return mapped;
                }
            }

            object dataDir = AppDomain.CurrentDomain.GetData("DataDirectory");
            if (dataDir != null && !string.IsNullOrEmpty(dataDir.ToString()))
            {
                return dataDir.ToString();
            }

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
        }

        private static void CreateLocalDbFile(string mdfPath, string ldfPath, string tempCatalogName)
        {
            if (File.Exists(ldfPath))
            {
                try { File.Delete(ldfPath); } catch { }
            }

            const string masterConnStr = @"Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=30";
            using (SqlConnection conn = new SqlConnection(masterConnStr))
            {
                conn.Open();

                string cleanupSql = @"
                    DECLARE @dbName NVARCHAR(255);
                    SELECT TOP 1 @dbName = d.name
                    FROM sys.databases d
                    INNER JOIN sys.master_files mf ON d.database_id = mf.database_id
                    WHERE mf.physical_name = @MdfPath OR d.name = @MdfPath OR d.name = @TempName;

                    IF @dbName IS NOT NULL
                    BEGIN
                        DECLARE @sql NVARCHAR(MAX);
                        SET @sql = N'ALTER DATABASE [' + REPLACE(@dbName, N']', N']]') + N'] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [' + REPLACE(@dbName, N']', N']]') + N'];';
                        EXEC(@sql);
                    END";

                using (SqlCommand cleanupCmd = new SqlCommand(cleanupSql, conn))
                {
                    cleanupCmd.Parameters.AddWithValue("@MdfPath", mdfPath);
                    cleanupCmd.Parameters.AddWithValue("@TempName", tempCatalogName);
                    try { cleanupCmd.ExecuteNonQuery(); } catch { }
                }

                string escapedMdf = mdfPath.Replace("'", "''");
                string escapedLdf = ldfPath.Replace("'", "''");

                string createSql = string.Format(
                    CultureInfo.InvariantCulture,
                    "CREATE DATABASE [{0}] ON PRIMARY (NAME = N'{0}_Data', FILENAME = N'{1}') LOG ON (NAME = N'{0}_Log', FILENAME = N'{2}');",
                    tempCatalogName,
                    escapedMdf,
                    escapedLdf
                );

                using (SqlCommand createCmd = new SqlCommand(createSql, conn))
                {
                    createCmd.ExecuteNonQuery();
                }

                string detachSql = string.Format(
                    CultureInfo.InvariantCulture,
                    "ALTER DATABASE [{0}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; EXEC sp_detach_db N'{0}', 'true';",
                    tempCatalogName
                );

                using (SqlCommand detachCmd = new SqlCommand(detachSql, conn))
                {
                    detachCmd.ExecuteNonQuery();
                }
            }
        }

        private static void RunSchemaScript(string appDataPath)
        {
            string schemaFile = Path.Combine(appDataPath, "airline-schema.sql");
            if (!File.Exists(schemaFile))
            {
                return;
            }

            string scriptContent = File.ReadAllText(schemaFile);
            string[] batches = Regex.Split(scriptContent, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                foreach (string batch in batches)
                {
                    string trimmed = batch.Trim();
                    if (string.IsNullOrEmpty(trimmed))
                    {
                        continue;
                    }

                    using (SqlCommand cmd = new SqlCommand(trimmed, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private static void SeedDefaultAirplanes()
        {
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                UpsertAirplane(conn, "AP-737-01", "Caribbean Airlines", "Boeing 737 MAX 8", 24, 6);
                UpsertAirplane(conn, "AP-A320-02", "JetBlue Airways", "Airbus A320neo", 25, 6);
                UpsertAirplane(conn, "AP-787-03", "British Airways", "Boeing 787-9 Dreamliner", 32, 6);
                UpsertAirplane(conn, "AP-737-04", "American Airlines", "Boeing 737-800", 26, 6);
                UpsertAirplane(conn, "AP-A220-05", "Air Canada", "Airbus A220-300", 22, 5);
                UpsertAirplane(conn, "AP-E190-06", "Island Sky Express", "Embraer E190", 20, 4);
            }
        }

        private static void UpsertAirplane(SqlConnection conn, string airplaneId, string airlineName, string model, int seatRows, int seatsPerRow)
        {
            const string sql = @"
                SET QUOTED_IDENTIFIER ON;
                IF NOT EXISTS (SELECT 1 FROM dbo.Airplanes WHERE AirplaneId = @AirplaneId)
                BEGIN
                    INSERT INTO dbo.Airplanes (AirplaneId, AirlineName, Model, SeatRows, SeatsPerRow, IsActive)
                    VALUES (@AirplaneId, @AirlineName, @Model, @SeatRows, @SeatsPerRow, 1);
                END";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20).Value = airplaneId;
                cmd.Parameters.Add("@AirlineName", SqlDbType.NVarChar, 100).Value = airlineName;
                cmd.Parameters.Add("@Model", SqlDbType.NVarChar, 80).Value = model;
                cmd.Parameters.Add("@SeatRows", SqlDbType.Int).Value = seatRows;
                cmd.Parameters.Add("@SeatsPerRow", SqlDbType.Int).Value = seatsPerRow;
                cmd.ExecuteNonQuery();
            }
        }

        private static void EnsureRollingFlightSchedule(int daysAhead)
        {
            List<SeedRouteTemplate> routes = new List<SeedRouteTemplate>
            {
                new SeedRouteTemplate
                {
                    Prefix = "JM-KIN", DepartureCountry = "Jamaica", DepartureCity = "Kingston",
                    MorningArrivalCountry = "United States", MorningArrivalCity = "Miami", MorningAirplaneId = "AP-737-01", MorningHour = 8, MorningMinute = 15, MorningPrice = 285.00m,
                    AfternoonArrivalCountry = "United States", AfternoonArrivalCity = "New York", AfternoonAirplaneId = "AP-A320-02", AfternoonHour = 14, AfternoonMinute = 45, AfternoonPrice = 365.00m
                },
                new SeedRouteTemplate
                {
                    Prefix = "JM-MBJ", DepartureCountry = "Jamaica", DepartureCity = "Montego Bay",
                    MorningArrivalCountry = "United States", MorningArrivalCity = "Miami", MorningAirplaneId = "AP-737-04", MorningHour = 9, MorningMinute = 0, MorningPrice = 275.00m,
                    AfternoonArrivalCountry = "Canada", AfternoonArrivalCity = "Toronto", AfternoonAirplaneId = "AP-A220-05", AfternoonHour = 15, AfternoonMinute = 30, AfternoonPrice = 395.00m
                },
                new SeedRouteTemplate
                {
                    Prefix = "US-MIA", DepartureCountry = "United States", DepartureCity = "Miami",
                    MorningArrivalCountry = "Jamaica", MorningArrivalCity = "Kingston", MorningAirplaneId = "AP-737-01", MorningHour = 10, MorningMinute = 20, MorningPrice = 290.00m,
                    AfternoonArrivalCountry = "Jamaica", AfternoonArrivalCity = "Montego Bay", AfternoonAirplaneId = "AP-737-04", AfternoonHour = 16, AfternoonMinute = 10, AfternoonPrice = 310.00m
                },
                new SeedRouteTemplate
                {
                    Prefix = "US-NYC", DepartureCountry = "United States", DepartureCity = "New York",
                    MorningArrivalCountry = "Jamaica", MorningArrivalCity = "Kingston", MorningAirplaneId = "AP-A320-02", MorningHour = 7, MorningMinute = 45, MorningPrice = 355.00m,
                    AfternoonArrivalCountry = "Barbados", AfternoonArrivalCity = "Bridgetown", AfternoonAirplaneId = "AP-737-04", AfternoonHour = 13, AfternoonMinute = 50, AfternoonPrice = 410.00m
                },
                new SeedRouteTemplate
                {
                    Prefix = "CA-YYZ", DepartureCountry = "Canada", DepartureCity = "Toronto",
                    MorningArrivalCountry = "Jamaica", MorningArrivalCity = "Montego Bay", MorningAirplaneId = "AP-A220-05", MorningHour = 8, MorningMinute = 30, MorningPrice = 385.00m,
                    AfternoonArrivalCountry = "Jamaica", AfternoonArrivalCity = "Kingston", AfternoonAirplaneId = "AP-737-01", AfternoonHour = 15, AfternoonMinute = 15, AfternoonPrice = 420.00m
                },
                new SeedRouteTemplate
                {
                    Prefix = "UK-LON", DepartureCountry = "United Kingdom", DepartureCity = "London",
                    MorningArrivalCountry = "Jamaica", MorningArrivalCity = "Kingston", MorningAirplaneId = "AP-787-03", MorningHour = 9, MorningMinute = 40, MorningPrice = 690.00m,
                    AfternoonArrivalCountry = "Barbados", AfternoonArrivalCity = "Bridgetown", AfternoonAirplaneId = "AP-787-03", AfternoonHour = 14, AfternoonMinute = 20, AfternoonPrice = 720.00m
                },
                new SeedRouteTemplate
                {
                    Prefix = "BB-BGI", DepartureCountry = "Barbados", DepartureCity = "Bridgetown",
                    MorningArrivalCountry = "Jamaica", MorningArrivalCity = "Kingston", MorningAirplaneId = "AP-E190-06", MorningHour = 9, MorningMinute = 10, MorningPrice = 265.00m,
                    AfternoonArrivalCountry = "United States", AfternoonArrivalCity = "Miami", AfternoonAirplaneId = "AP-737-01", AfternoonHour = 16, AfternoonMinute = 40, AfternoonPrice = 335.00m
                }
            };

            DateTime startDate = DateTime.Today;
            DateTime endDate = startDate.AddDays(daysAhead);

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                HashSet<string> existingIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (SqlCommand existingCmd = new SqlCommand("SELECT FlightId FROM dbo.Flights WHERE DepartureDateTime >= @FromDate", conn))
                {
                    existingCmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = startDate;
                    using (SqlDataReader reader = existingCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            existingIds.Add(reader.GetString(0));
                        }
                    }
                }

                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    const string insertSql = @"
                        INSERT INTO dbo.Flights
                            (FlightId, AirplaneId, DepartureCountry, DepartureCity, ArrivalCountry, ArrivalCity, DepartureDateTime, Price, Currency, Status)
                        VALUES
                            (@FlightId, @AirplaneId, @DepartureCountry, @DepartureCity, @ArrivalCountry, @ArrivalCity, @DepartureDateTime, @Price, N'USD', N'Scheduled');";

                    using (SqlCommand cmd = new SqlCommand(insertSql, conn, tx))
                    {
                        SqlParameter pFlightId = cmd.Parameters.Add("@FlightId", SqlDbType.NVarChar, 30);
                        SqlParameter pAirplaneId = cmd.Parameters.Add("@AirplaneId", SqlDbType.NVarChar, 20);
                        SqlParameter pDepCountry = cmd.Parameters.Add("@DepartureCountry", SqlDbType.NVarChar, 80);
                        SqlParameter pDepCity = cmd.Parameters.Add("@DepartureCity", SqlDbType.NVarChar, 80);
                        SqlParameter pArrCountry = cmd.Parameters.Add("@ArrivalCountry", SqlDbType.NVarChar, 80);
                        SqlParameter pArrCity = cmd.Parameters.Add("@ArrivalCity", SqlDbType.NVarChar, 80);
                        SqlParameter pDepTime = cmd.Parameters.Add("@DepartureDateTime", SqlDbType.DateTime);
                        SqlParameter pPrice = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
                        pPrice.Precision = 10;
                        pPrice.Scale = 2;

                        for (DateTime day = startDate; day <= endDate; day = day.AddDays(1))
                        {
                            string dateStamp = day.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                            decimal weekendSurcharge = (day.DayOfWeek == DayOfWeek.Friday || day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday)
                                ? 25.00m
                                : 0.00m;

                            foreach (SeedRouteTemplate route in routes)
                            {
                                string morningId = route.Prefix + "-" + dateStamp + "-1";
                                if (!existingIds.Contains(morningId))
                                {
                                    pFlightId.Value = morningId;
                                    pAirplaneId.Value = route.MorningAirplaneId;
                                    pDepCountry.Value = route.DepartureCountry;
                                    pDepCity.Value = route.DepartureCity;
                                    pArrCountry.Value = route.MorningArrivalCountry;
                                    pArrCity.Value = route.MorningArrivalCity;
                                    pDepTime.Value = day.AddHours(route.MorningHour).AddMinutes(route.MorningMinute);
                                    pPrice.Value = route.MorningPrice + weekendSurcharge;
                                    cmd.ExecuteNonQuery();
                                }

                                string afternoonId = route.Prefix + "-" + dateStamp + "-2";
                                if (!existingIds.Contains(afternoonId))
                                {
                                    pFlightId.Value = afternoonId;
                                    pAirplaneId.Value = route.AfternoonAirplaneId;
                                    pDepCountry.Value = route.DepartureCountry;
                                    pDepCity.Value = route.DepartureCity;
                                    pArrCountry.Value = route.AfternoonArrivalCountry;
                                    pArrCity.Value = route.AfternoonArrivalCity;
                                    pDepTime.Value = day.AddHours(route.AfternoonHour).AddMinutes(route.AfternoonMinute);
                                    pPrice.Value = route.AfternoonPrice + weekendSurcharge;
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }

                    tx.Commit();
                }
            }
        }
    }
}
