<%@ Page Title="Vacation search results" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="SearchResults.aspx.cs" Inherits="JTBVacationBooking.SearchResults" %>
<asp:Content ID="SearchStyles" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .demo-notice { padding: 12px 16px; background: #fff7df; border: 1px solid #e8d7a3; border-radius: 8px; color: #684c17; margin-bottom: 20px; }
        .option-list { display: block; margin-bottom: 20px; font-size: 14px; }
        .option-list td { padding: 8px 0; vertical-align: top; }
        .option-list label { line-height: 1.6; margin-left: 5px; overflow-wrap: anywhere; }
        .selection-panel { margin-top: 22px; min-height: 0; }
        .selection-message { display: block; margin-top: 12px; white-space: pre-line; line-height: 1.6; }
        .passenger-fields { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 12px; margin: 10px 0 20px; }
        .passenger-fields label { display: block; margin-bottom: 4px; }
        .passenger-fields input { width: 100%; padding: 9px; box-sizing: border-box; border: 1px solid #cdd9df; border-radius: 6px; }
    </style>
</asp:Content>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="results-heading">
        <p class="eyebrow">YOUR SEARCH</p>
        <h1>Available vacation options</h1>
        <asp:Literal ID="SearchSummary" runat="server" />
        <a href="Default.aspx" class="text-link">Click To Edit search</a>
    </section>
    <p class="demo-notice"><asp:Literal ID="ServiceNotice" runat="server" Mode="Encode" /></p>
    <div class="results-grid">
        <section class="result-panel">
            <div class="panel-heading">
                <div><p class="eyebrow">AIR TRAVEL</p><h2>Flights</h2></div>
            </div>
            <p class="muted">Choose one departure flight and one return flight. Prices are per adult; confirm the currency with the airline service.</p>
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
                <div><p class="eyebrow">AT SEA</p><h2>Cruises &amp; rooms</h2></div>
            </div>
            <p class="muted">Choose one cruise and room type for the vacation period.</p>
            <asp:PlaceHolder ID="CruiseResultsPlaceholder" runat="server">
                <h3>Available cruise and room combinations</h3>
                <asp:RadioButtonList ID="CruiseRooms" runat="server" CssClass="option-list" />
                <p class="muted"><asp:Literal ID="CruiseStatus" runat="server" Mode="Encode" /></p>
            </asp:PlaceHolder>
        </section>
    </div>
    <section class="result-panel selection-panel">
        <h2>Review your selections</h2>
        <asp:Button ID="ReviewButton" runat="server" Text="Review selection" CssClass="primary-button" OnClick="ReviewButton_Click" CausesValidation="false" />
        <div class="selection-message" role="status"><asp:Literal ID="SelectionMessage" runat="server" Mode="Encode" /></div>

        <asp:Panel ID="BookingPanel" runat="server" Visible="false">
            <h3>Passenger details</h3>
            <p class="muted">Enter each adult's details. The first passenger is the lead guest for the selected cruise room. Use fictional details in demo mode.</p>
            <asp:Panel ID="Passenger1" runat="server" Visible="false">
                <h4>Adult 1</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name1" Text="Full name" /><asp:TextBox ID="Name1" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob1" Text="Date of birth" /><asp:TextBox ID="Dob1" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger2" runat="server" Visible="false">
                <h4>Adult 2</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name2" Text="Full name" /><asp:TextBox ID="Name2" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob2" Text="Date of birth" /><asp:TextBox ID="Dob2" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger3" runat="server" Visible="false">
                <h4>Adult 3</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name3" Text="Full name" /><asp:TextBox ID="Name3" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob3" Text="Date of birth" /><asp:TextBox ID="Dob3" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger4" runat="server" Visible="false">
                <h4>Adult 4</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name4" Text="Full name" /><asp:TextBox ID="Name4" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob4" Text="Date of birth" /><asp:TextBox ID="Dob4" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger5" runat="server" Visible="false">
                <h4>Adult 5</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name5" Text="Full name" /><asp:TextBox ID="Name5" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob5" Text="Date of birth" /><asp:TextBox ID="Dob5" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger6" runat="server" Visible="false">
                <h4>Adult 6</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name6" Text="Full name" /><asp:TextBox ID="Name6" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob6" Text="Date of birth" /><asp:TextBox ID="Dob6" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger7" runat="server" Visible="false">
                <h4>Adult 7</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name7" Text="Full name" /><asp:TextBox ID="Name7" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob7" Text="Date of birth" /><asp:TextBox ID="Dob7" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID="Passenger8" runat="server" Visible="false">
                <h4>Adult 8</h4>
                <div class="passenger-fields">
                    <div><asp:Label runat="server" AssociatedControlID="Name8" Text="Full name" /><asp:TextBox ID="Name8" runat="server" MaxLength="120" EnableViewState="false" /></div>
                    <div><asp:Label runat="server" AssociatedControlID="Dob8" Text="Date of birth" /><asp:TextBox ID="Dob8" runat="server" TextMode="Date" EnableViewState="false" /></div>
                </div>
            </asp:Panel>
            <asp:Button ID="BookButton" runat="server" Text="Confirm booking" CssClass="primary-button" OnClick="BookButton_Click" CausesValidation="false" />
        </asp:Panel>
        <div class="selection-message" role="status"><asp:Literal ID="BookingMessage" runat="server" Mode="Encode" EnableViewState="false" /></div>
    </section>
</asp:Content>
