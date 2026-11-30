using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Web.Hosting;

namespace JTBVacationBooking
{
    /// <summary>
    /// Ensures the main Vacation Booking LocalDB database (App_Data\JTBVacationBooking.mdf)
    /// and dbo.Users table exist on startup and seeds a demo account for frictionless testing.
    /// Remains safe if a teammate configures .\SQLEXPRESS without AttachDbFilename.
    /// </summary>
    public static class VacationDatabaseHelper
    {
        private static readonly object InitLock = new object();
        private static bool _isInitialized = false;

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["DefaultConnection"];
                if (settings != null && !string.IsNullOrEmpty(settings.ConnectionString))
                {
                    return settings.ConnectionString;
                }

                return @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\JTBVacationBooking.mdf;Integrated Security=True;Connect Timeout=30";
            }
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
                        string mdfPath = Path.Combine(appDataPath, "JTBVacationBooking.mdf");
                        string ldfPath = Path.Combine(appDataPath, "JTBVacationBooking_log.ldf");

                        if (!File.Exists(mdfPath))
                        {
                            CreateLocalDbFile(mdfPath, ldfPath, "JTBVacationDB_Init");
                        }
                    }

                    EnsureUsersTableAndDemoAccount();
                    _isInitialized = true;
                }
                catch (Exception ex)
                {
                    Trace.TraceError("VacationDatabaseHelper.EnsureDatabaseInitialized failed: {0}", ex.ToString());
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

        private static void EnsureUsersTableAndDemoAccount()
        {
            const string createTableSql = @"
                IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Users
                    (
                        UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
                        FullName NVARCHAR(120) NOT NULL,
                        Email NVARCHAR(254) NOT NULL,
                        PasswordHash VARBINARY(32) NOT NULL,
                        PasswordSalt VARBINARY(16) NOT NULL,
                        IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
                        CreatedAt DATETIME NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (GETDATE()),
                        CONSTRAINT UQ_Users_Email UNIQUE (Email)
                    );
                END;";

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(createTableSql, conn))
                {
                    cmd.ExecuteNonQuery();
                }

                byte[] salt;
                byte[] hash = PasswordHasher.HashPassword("Demo@1234", out salt);

                const string seedDemoUserSql = @"
                    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = @Email)
                    BEGIN
                        INSERT INTO dbo.Users (FullName, Email, PasswordHash, PasswordSalt, IsActive, CreatedAt)
                        VALUES (@FullName, @Email, @PasswordHash, @PasswordSalt, 1, GETDATE());
                    END;";

                using (SqlCommand seedCmd = new SqlCommand(seedDemoUserSql, conn))
                {
                    seedCmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 120).Value = "JTB Demo Traveler";
                    seedCmd.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = "demo@jtbvacation.com";
                    seedCmd.Parameters.Add("@PasswordHash", SqlDbType.VarBinary, 32).Value = hash;
                    seedCmd.Parameters.Add("@PasswordSalt", SqlDbType.VarBinary, 16).Value = salt;
                    seedCmd.ExecuteNonQuery();
                }
            }
        }
    }
}
