using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using JTBVacationBooking.Airline.Models;

namespace JTBVacationBooking
{
    public partial class Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["UserId"] == null)
            {
                Response.Redirect("~/Login.aspx?returnUrl=" + Server.UrlEncode("~/Default.aspx"), true);
                return;
            }

            BindAirlineRouteSuggestions();

            if (!IsPostBack)
            {
                string minDate = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                StartDate.Attributes["min"] = minDate;
                EndDate.Attributes["min"] = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                if (string.IsNullOrEmpty(StartDate.Text))
                {
                    StartDate.Text = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                if (string.IsNullOrEmpty(EndDate.Text))
                {
                    EndDate.Text = DateTime.Today.AddDays(9).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
            }
        }

        private void BindAirlineRouteSuggestions()
        {
            try
            {
                List<RouteHint> routes = AirlineService.GetRouteHints();
                if (routes.Count == 0)
                {
                    LitAvailableRoutes.Text = "Jamaica (Kingston, Montego Bay), United States (Miami, New York)";
                    return;
                }

                List<string> countries = routes.Select(r => r.Country).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c).ToList();
                List<string> cities = routes.Select(r => r.City).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c).ToList();

                StringBuilder sb = new StringBuilder();
                sb.Append("<datalist id=\"country-suggestions\">");
                foreach (string country in countries)
                {
                    sb.Append("<option value=\"").Append(HttpUtility.HtmlAttributeEncode(country)).Append("\"></option>");
                }
                sb.Append("</datalist><datalist id=\"city-suggestions\">");
                foreach (string city in cities)
                {
                    sb.Append("<option value=\"").Append(HttpUtility.HtmlAttributeEncode(city)).Append("\"></option>");
                }
                sb.Append("</datalist>");
                LitRouteDatalists.Text = sb.ToString();

                List<string> grouped = routes
                    .GroupBy(r => r.Country, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.Key + " (" + string.Join(", ", g.Select(x => x.City)) + ")")
                    .ToList();
                LitAvailableRoutes.Text = string.Join(" · ", grouped);
            }
            catch
            {
                LitAvailableRoutes.Text = "Jamaica (Kingston, Montego Bay) · United States (Miami, New York) · Canada (Toronto) · United Kingdom (London) · Barbados (Bridgetown)";
            }
        }

        protected void SearchButton_Click(object sender, EventArgs e)
        {
            Page.Validate("VacationSearch");
            if (!Page.IsValid) return;

            DateTime startDate;
            DateTime endDate;
            bool validStart = DateTime.TryParseExact(StartDate.Text, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate);
            bool validEnd = DateTime.TryParseExact(EndDate.Text, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out endDate);

            if (!validStart || !validEnd)
            {
                SearchMessage.Text = "Please enter valid travel dates.";
                return;
            }

            if (startDate.Date < DateTime.Today)
            {
                SearchMessage.Text = "The start date cannot be in the past.";
                return;
            }

            if (endDate.Date <= startDate.Date)
            {
                SearchMessage.Text = "The end date must be after the start date.";
                return;
            }

            string url = "~/SearchResults.aspx" +
                "?departureCountry=" + Server.UrlEncode(DepartureCountry.Text.Trim()) +
                "&departureCity=" + Server.UrlEncode(DepartureCity.Text.Trim()) +
                "&destinationCountry=" + Server.UrlEncode(DestinationCountry.Text.Trim()) +
                "&destinationCity=" + Server.UrlEncode(DestinationCity.Text.Trim()) +
                "&startDate=" + Server.UrlEncode(startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) +
                "&endDate=" + Server.UrlEncode(endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) +
                "&adults=" + Server.UrlEncode(Adults.SelectedValue);

            Response.Redirect(url, true);
        }
    }
}
