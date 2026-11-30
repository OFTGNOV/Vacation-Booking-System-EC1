<%@ Page Title="Vacation search results" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="SearchResults.aspx.cs" Inherits="JTBVacationBooking.SearchResults" %>
<asp:Content ID="SearchStyles" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .service-banner {
            padding: 13px 18px;
            background: #edf7f6;
            border: 1px solid #b5deda;
            border-radius: 10px;
            color: #123047;
            font-size: 13.5px;
            font-weight: 600;
            margin-bottom: 22px;
        }
        .option-list {
            display: block;
            width: 100%;
            margin-bottom: 18px;
            border-collapse: separate;
            border-spacing: 0 8px;
            font-size: 14px;
        }
        .option-list td {
            padding: 11px 14px;
            border: 1px solid #d5e2e6;
            border-radius: 10px;
            background: #fbfdfd;
            vertical-align: middle;
        }
        .option-list td:hover {
            border-color: #1b8a83;
            background: #f2faf9;
        }
        .option-list input[type="radio"] {
            width: 17px;
            height: 17px;
            vertical-align: middle;
            margin-right: 8px;
        }
        .option-list label {
            line-height: 1.55;
            font-weight: 600;
            color: #183242;
            cursor: pointer;
            overflow-wrap: anywhere;
        }
        .selection-panel {
            margin-top: 24px;
            min-height: 0;
        }
        .selection-message {
            display: block;
            margin-top: 14px;
            padding: 12px 15px;
            border-radius: 10px;
            background: #f6fafa;
            border: 1px solid #dbe6ea;
            white-space: pre-line;
            line-height: 1.65;
            font-size: 14px;
        }
        .selection-message:empty {
            display: none;
        }
        .passenger-card {
            border: 1px solid #dce6ea;
            border-radius: 12px;
            padding: 14px 16px;
            margin: 12px 0;
            background: #fbfdfd;
        }
        .passenger-card h4 {
            margin: 0 0 10px;
            color: #123047;
        }
        .passenger-fields {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 14px;
        }
        .passenger-fields label {
            display: block;
            margin-bottom: 5px;
            font-size: 13px;
            font-weight: 700;
            color: #264352;
        }
        .passenger-fields input {
            width: 100%;
            min-height: 48px;
            padding: 10px 12px;
            box-sizing: border-box;
            border: 1px solid #6f838d;
            border-radius: 8px;
            font: inherit;
            font-size: 16px;
        }
    </style>
</asp:Content>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="results-heading">
        <p class="eyebrow">YOUR SEARCH</p>
        <h1>Available vacation options</h1>
        <asp:Literal ID="SearchSummary" runat="server" />
        <a href="Default.aspx" class="text-link">&larr; Edit vacation search</a>
    </section>

    <div class="service-banner" role="status" aria-live="polite">
        <asp:Literal ID="ServiceNotice" runat="server" Mode="Encode" />
    </div>

    <div class="results-grid">
        <section class="result-panel">
            <div class="panel-heading">
                <div>
                    <p class="eyebrow">AIR TRAVEL &middot; LIVE AIRLINE SERVICE</p>
                    <h2>Flights</h2>
                </div>
                <a href="Airline/Bookings.aspx" class="text-link">View Airline Manifest &rarr;</a>
            </div>
            <p class="muted">Choose one departure flight and one return flight. Prices are per adult.</p>
            <asp:PlaceHolder ID="FlightResultsPlaceholder" runat="server">
                <h3>Departure flights</h3>
                <asp:RadioButtonList ID="DepartureFlights" runat="server" CssClass="option-list" />
                <p class="muted"><asp:Literal ID="DepartureStatus" runat="server" Mode="Encode" /></p>
                <h3>Return flights</h3>
                <asp:RadioButtonList ID="ReturnFlights" runat="server" CssClass="option-list" />
                <p class="muted"><asp:Literal ID="ReturnStatus" runat="server" Mode="Encode" /></p>
            </asp:PlaceHolder>
        </section>

        <section class="result-panel">
            <div class="panel-heading">
                <div>
                    <p class="eyebrow">AT SEA &middot; CRUISE ACCOMMODATIONS</p>
                    <h2>Cruises &amp; rooms</h2>
                </div>
            </div>
            <p class="muted">Choose one cruise and room type for your travel window.</p>
            <asp:PlaceHolder ID="CruiseResultsPlaceholder" runat="server">
                <h3>Available cruise and room combinations</h3>
                <asp:RadioButtonList ID="CruiseRooms" runat="server" CssClass="option-list" />
                <p class="muted"><asp:Literal ID="CruiseStatus" runat="server" Mode="Encode" /></p>
            </asp:PlaceHolder>
        </section>
    </div>

    <section class="result-panel selection-panel">
        <h2>Review &amp; confirm reservation</h2>
        <asp:Button ID="ReviewButton" runat="server" Text="Review selection" CssClass="primary-button" OnClick="ReviewButton_Click" CausesValidation="false" />
        <div class="selection-message" role="status" aria-live="polite"><asp:Literal ID="SelectionMessage" runat="server" Mode="Encode" /></div>

        <asp:Panel ID="BookingPanel" runat="server" Visible="false">
            <h3>Passenger details</h3>
            <p class="muted">Enter each adult's full name and date of birth (must be 18 or older on departure). The first passenger is the lead guest for the cruise cabin.</p>
            <asp:Panel ID="Passenger1" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 1 (Lead Guest)</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name1" Text="Full name" /><asp:TextBox ID="Name1" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob1" Text="Date of birth" /><asp:TextBox ID="Dob1" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger2" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 2</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name2" Text="Full name" /><asp:TextBox ID="Name2" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob2" Text="Date of birth" /><asp:TextBox ID="Dob2" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger3" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 3</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name3" Text="Full name" /><asp:TextBox ID="Name3" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob3" Text="Date of birth" /><asp:TextBox ID="Dob3" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger4" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 4</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name4" Text="Full name" /><asp:TextBox ID="Name4" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob4" Text="Date of birth" /><asp:TextBox ID="Dob4" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger5" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 5</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name5" Text="Full name" /><asp:TextBox ID="Name5" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob5" Text="Date of birth" /><asp:TextBox ID="Dob5" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger6" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 6</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name6" Text="Full name" /><asp:TextBox ID="Name6" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob6" Text="Date of birth" /><asp:TextBox ID="Dob6" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger7" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 7</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name7" Text="Full name" /><asp:TextBox ID="Name7" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob7" Text="Date of birth" /><asp:TextBox ID="Dob7" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger8" runat="server" Visible="false" CssClass="passenger-card">
                <h4>Adult 8</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name8" Text="Full name" /><asp:TextBox ID="Name8" runat="server" MaxLength="120" autocomplete="name" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob8" Text="Date of birth" /><asp:TextBox ID="Dob8" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Button ID="BookButton" runat="server" Text="Confirm booking" CssClass="primary-button" OnClick="BookButton_Click" CausesValidation="false" />
        </asp:Panel>
        <div class="selection-message" role="status" aria-live="polite"><asp:Literal ID="BookingMessage" runat="server" Mode="Encode" EnableViewState="false" /></div>
    </section>
</asp:Content>
