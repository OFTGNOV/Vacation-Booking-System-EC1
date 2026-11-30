using System;
using System.Diagnostics;
using System.Net;
using System.Web;
using JTBVacationBooking.Airline.Models;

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
                Trace.TraceError("VacationDatabaseHelper initialization failed in Application_Start: {0}", ex.ToString());
            }

            try
            {
                AirlineDatabaseHelper.EnsureDatabaseInitialized();
            }
            catch (Exception ex)
            {
                Trace.TraceError("AirlineDatabaseHelper initialization failed in Application_Start: {0}", ex.ToString());
            }
        }
    }
}
