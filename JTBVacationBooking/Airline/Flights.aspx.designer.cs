namespace JTBVacationBooking.Airline
{
    public partial class FlightsPage
    {
        protected global::System.Web.UI.WebControls.Panel StatusPanel;
        protected global::System.Web.UI.WebControls.Literal LitStatus;
        protected global::System.Web.UI.WebControls.Literal LitFormHeading;
        protected global::System.Web.UI.WebControls.HiddenField HfEditMode;
        protected global::System.Web.UI.WebControls.TextBox TxtFlightId;
        protected global::System.Web.UI.WebControls.DropDownList DdlAirplane;
        protected global::System.Web.UI.WebControls.TextBox TxtDepCountry;
        protected global::System.Web.UI.WebControls.TextBox TxtDepCity;
        protected global::System.Web.UI.WebControls.TextBox TxtArrCountry;
        protected global::System.Web.UI.WebControls.TextBox TxtArrCity;
        protected global::System.Web.UI.WebControls.TextBox TxtDepDate;
        protected global::System.Web.UI.WebControls.TextBox TxtDepTime;
        protected global::System.Web.UI.WebControls.TextBox TxtPrice;
        protected global::System.Web.UI.WebControls.DropDownList DdlStatus;
        protected global::System.Web.UI.WebControls.Button BtnSaveFlight;
        protected global::System.Web.UI.WebControls.Button BtnResetFlight;
        protected global::System.Web.UI.WebControls.TextBox FilterCountry;
        protected global::System.Web.UI.WebControls.TextBox FilterCity;
        protected global::System.Web.UI.WebControls.TextBox FilterDate;
        protected global::System.Web.UI.WebControls.Button BtnFilter;
        protected global::System.Web.UI.WebControls.Button BtnClearFilter;
        protected global::System.Web.UI.WebControls.Button BtnShowAllUpcoming;
        protected global::System.Web.UI.WebControls.Literal LitFlightCount;
        protected global::System.Web.UI.WebControls.Repeater RptFlights;
    }
}
