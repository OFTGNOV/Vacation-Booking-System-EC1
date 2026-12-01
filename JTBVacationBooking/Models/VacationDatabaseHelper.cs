using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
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
        private const string CatalogName = "JTBVacationBooking_Local";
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

                return @"Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=JTBVacationBooking_Local;Integrated Security=True;Connect Timeout=10";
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
                    if (connStr.IndexOf("(LocalDB)", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string mdfPath = Path.Combine(appDataPath, "JTBVacationBooking.mdf");
                        string ldfPath = Path.Combine(appDataPath, "JTBVacationBooking_log.ldf");
                        EnsureLocalDbCatalogOnline(mdfPath, ldfPath, CatalogName, appDataPath);
                    }

                    EnsureUsersTableAndDemoAccount();
                    _isInitialized = true;
                }
                catch (Exception ex)
                {
                    LogDiagnosticError("VacationDatabaseHelper.EnsureDatabaseInitialized", ex);
                    throw;
                }
            }
        }

        internal static void LogDiagnosticError(string context, Exception ex)
        {
            Trace.TraceError("{0} failed: {1}", context, ex);
            try
            {
                string logPath = Path.Combine(GetAppDataFolderPath(), "last-error.log");
                File.AppendAllText(logPath, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "] " + context + Environment.NewLine + ex + Environment.NewLine + Environment.NewLine);
            }
            catch
            {
            }
        }

        internal static string GetAppDataFolderPath()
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

        internal static void RunSchemaScript(string connectionString, string schemaFileName)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Connection string is required.", "connectionString");
            }

            if (string.IsNullOrWhiteSpace(schemaFileName))
            {
                throw new ArgumentException("Schema file name is required.", "schemaFileName");
            }

            string schemaFile = Path.Combine(GetAppDataFolderPath(), schemaFileName);
            if (!File.Exists(schemaFile))
            {
                throw new FileNotFoundException("Database schema script was not found.", schemaFile);
            }

            string scriptContent = File.ReadAllText(schemaFile);
            string[] batches = Regex.Split(scriptContent, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            using (SqlConnection conn = new SqlConnection(connectionString))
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

        internal static void EnsureLocalDbCatalogOnline(string mdfPath, string ldfPath, string catalogName, string currentAppDataDir)
        {
            const string masterConnStr = @"Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=15";
            using (SqlConnection conn = new SqlConnection(masterConnStr))
            {
                conn.Open();

                // 1. Purge any stale catalog pointing to moved/deleted project paths or broken state
                const string purgeStaleSql = @"
                    DECLARE @staleName NVARCHAR(255);
                    DECLARE stale_cursor CURSOR FAST_FORWARD FOR
                        SELECT DISTINCT d.name
                        FROM sys.databases d
                        LEFT JOIN sys.master_files mf ON d.database_id = mf.database_id AND mf.file_id = 1
                        WHERE d.database_id > 4
                          AND (
                                (d.name = @CatalogName AND (mf.physical_name IS NULL OR LOWER(mf.physical_name) <> LOWER(@MdfPath) OR d.state <> 0))
                             OR (mf.physical_name IS NOT NULL AND LOWER(mf.physical_name) = LOWER(@MdfPath) AND (d.name <> @CatalogName OR d.state <> 0))
                             OR (mf.physical_name LIKE N'%Vacation-Booking-System-EC1%' AND LOWER(LEFT(mf.physical_name, LEN(@AppDataPrefix))) <> LOWER(@AppDataPrefix))
                          );

                    OPEN stale_cursor;
                    FETCH NEXT FROM stale_cursor INTO @staleName;
                    WHILE @@FETCH_STATUS = 0
                    BEGIN
                        DECLARE @dropSql NVARCHAR(MAX);
                        BEGIN TRY
                            SET @dropSql = N'ALTER DATABASE [' + REPLACE(@staleName, N']', N']]') + N'] SET OFFLINE WITH ROLLBACK IMMEDIATE;';
                            EXEC(@dropSql);
                        END TRY
                        BEGIN CATCH
                        END CATCH;
                        BEGIN TRY
                            SET @dropSql = N'DROP DATABASE [' + REPLACE(@staleName, N']', N']]') + N'];';
                            EXEC(@dropSql);
                        END TRY
                        BEGIN CATCH
                        END CATCH;
                        FETCH NEXT FROM stale_cursor INTO @staleName;
                    END;
                    CLOSE stale_cursor;
                    DEALLOCATE stale_cursor;";

                using (SqlCommand purgeCmd = new SqlCommand(purgeStaleSql, conn))
                {
                    purgeCmd.CommandTimeout = 15;
                    purgeCmd.Parameters.Add("@CatalogName", SqlDbType.NVarChar, 255).Value = catalogName;
                    purgeCmd.Parameters.Add("@MdfPath", SqlDbType.NVarChar, 400).Value = mdfPath;
                    purgeCmd.Parameters.Add("@AppDataPrefix", SqlDbType.NVarChar, 400).Value = currentAppDataDir;
                    try { purgeCmd.ExecuteNonQuery(); } catch { }
                }

                // 2. Check if catalog is already online at the exact expected MDF path
                const string checkOnlineSql = @"
                    SELECT COUNT(*)
                    FROM sys.databases d
                    INNER JOIN sys.master_files mf ON d.database_id = mf.database_id AND mf.file_id = 1
                    WHERE d.name = @CatalogName AND d.state = 0 AND LOWER(mf.physical_name) = LOWER(@MdfPath);";

                using (SqlCommand checkCmd = new SqlCommand(checkOnlineSql, conn))
                {
                    checkCmd.Parameters.Add("@CatalogName", SqlDbType.NVarChar, 255).Value = catalogName;
                    checkCmd.Parameters.Add("@MdfPath", SqlDbType.NVarChar, 400).Value = mdfPath;
                    int onlineCount = Convert.ToInt32(checkCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    if (onlineCount > 0 && File.Exists(mdfPath))
                    {
                        return;
                    }
                }

                string escapedMdf = mdfPath.Replace("'", "''");
                string escapedLdf = ldfPath.Replace("'", "''");

                if (File.Exists(mdfPath))
                {
                    // Attach existing MDF file directly under the explicit catalog name
                    string attachSql = File.Exists(ldfPath)
                        ? string.Format(CultureInfo.InvariantCulture, "CREATE DATABASE [{0}] ON (FILENAME = N'{1}'), (FILENAME = N'{2}') FOR ATTACH;", catalogName, escapedMdf, escapedLdf)
                        : string.Format(CultureInfo.InvariantCulture, "CREATE DATABASE [{0}] ON (FILENAME = N'{1}') FOR ATTACH_REBUILD_LOG;", catalogName, escapedMdf);

                    try
                    {
                        using (SqlCommand attachCmd = new SqlCommand(attachSql, conn))
                        {
                            attachCmd.ExecuteNonQuery();
                        }
                        return;
                    }
                    catch
                    {
                        try { File.Delete(mdfPath); } catch { }
                        try { if (File.Exists(ldfPath)) File.Delete(ldfPath); } catch { }
                    }
                }

                if (File.Exists(ldfPath))
                {
                    try { File.Delete(ldfPath); } catch { }
                }

                // Create fresh database and keep it online (no sp_detach_db race!)
                string createSql = string.Format(
                    CultureInfo.InvariantCulture,
                    "CREATE DATABASE [{0}] ON PRIMARY (NAME = N'{0}_Data', FILENAME = N'{1}') LOG ON (NAME = N'{0}_Log', FILENAME = N'{2}');",
                    catalogName,
                    escapedMdf,
                    escapedLdf
                );

                using (SqlCommand createCmd = new SqlCommand(createSql, conn))
                {
                    createCmd.ExecuteNonQuery();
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
