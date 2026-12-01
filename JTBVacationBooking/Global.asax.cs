using System;
using System.Net;
using System.Web;
using JTBVacationBooking.Airline.Models;
using JTBVacationBooking.Cruise.Models;

namespace JTBVacationBooking
{
    public class Global : HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            try
            {
                VacationDatabaseHelper.EnsureDatabaseInitialized();
            }
            catch (Exception ex)
            {
                VacationDatabaseHelper.LogDiagnosticError("Application_Start(VacationDatabaseHelper)", ex);
            }

            try
            {
                AirlineDatabaseHelper.EnsureDatabaseInitialized();
            }
            catch (Exception ex)
            {
                VacationDatabaseHelper.LogDiagnosticError("Application_Start(AirlineDatabaseHelper)", ex);
            }

            try
            {
                CruiseDatabaseHelper.EnsureDatabaseInitialized();
            }
            catch (Exception ex)
            {
                VacationDatabaseHelper.LogDiagnosticError("Global.Application_Start (Cruise)", ex);
            }
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            Exception ex = Server.GetLastError();
            if (ex != null)
            {
                VacationDatabaseHelper.LogDiagnosticError("Application_Error", ex);
            }
        }
    }
}
