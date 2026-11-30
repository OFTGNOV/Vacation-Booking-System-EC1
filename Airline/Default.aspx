<%@ Page Title="Airline Dashboard" Language="C#" MasterPageFile="~/Airline/Airline.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="JTBVacationBooking.Airline.AirlineDefault" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">MEMBER 3 &middot; AIRLINE OPERATIONS</p>
            <h1>Airline System Overview</h1>
            <p>Manage aircraft capacity, flight schedules, passenger seat assignments, and both REST/JSON and SOAP web service endpoints backed by SQL Server LocalDB.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-primary" href="TestServices.aspx">Run Web Service Tests</a>
            <a class="btn btn-secondary" href="Flights.aspx">Manage Schedule</a>
        </div>
    </section>

    <section class="kpi-grid" aria-label="Airline Key Metrics">
        <div class="kpi-card">
            <span class="kpi-label">Active Fleet</span>
            <span class="kpi-value"><asp:Literal ID="LitActiveAirplanes" runat="server" /></span>
            <span class="kpi-sub">of <asp:Literal ID="LitTotalAirplanes" runat="server" /> registered aircraft</span>
        </div>
        <div class="kpi-card">
            <span class="kpi-label">Scheduled Flights</span>
            <span class="kpi-value"><asp:Literal ID="LitScheduledFlights" runat="server" /></span>
            <span class="kpi-sub"><asp:Literal ID="LitFlightsToday" runat="server" /> departing today</span>
        </div>
        <div class="kpi-card">
            <span class="kpi-label">Confirmed Bookings</span>
            <span class="kpi-value"><asp:Literal ID="LitConfirmedBookings" runat="server" /></span>
            <span class="kpi-sub">with assigned seat numbers</span>
        </div>
        <div class="kpi-card">
            <span class="kpi-label">Open Seat Inventory</span>
            <span class="kpi-value"><asp:Literal ID="LitAvailableSeats" runat="server" /></span>
            <span class="kpi-sub">across upcoming flights</span>
        </div>
    </section>

    <div class="two-col-grid">
        <section class="panel-card">
            <h2>Live Web Service Endpoints</h2>
            <p class="panel-subtitle">Connected to the main JTB Vacation Booking site and available for external clients.</p>
            <div tabindex="0" role="region" aria-labelledby="endpoints-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Method'; --label-3: 'Endpoint';">
                    <caption id="endpoints-caption">Published Airline Web Services</caption>
                    <thead>
                        <tr>
                            <th scope="col">Operation</th>
                            <th scope="col">Method</th>
                            <th scope="col">Endpoint URL</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <th scope="row">Flight Availability (JSON)</th>
                            <td><span class="pill pill-active">GET</span></td>
                            <td><code class="code-chip">/Airline/Services/AirlineAvailability.ashx</code></td>
                        </tr>
                        <tr>
                            <th scope="row">Flight Booking (JSON)</th>
                            <td><span class="pill pill-scheduled">POST</span></td>
                            <td><code class="code-chip">/Airline/Services/AirlineBooking.ashx</code></td>
                        </tr>
                        <tr>
                            <th scope="row">SOAP Web Service &amp; WSDL</th>
                            <td><span class="pill pill-seat">SOAP 1.1</span></td>
                            <td><a href="Services/AirlineWebService.asmx" target="_blank"><code class="code-chip">/Airline/Services/AirlineWebService.asmx?WSDL</code></a></td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </section>

        <section class="panel-card">
            <h2>Quick Portal Actions</h2>
            <p class="panel-subtitle">Jump directly to fleet configuration, scheduling, or passenger manifests.</p>
            <div class="button-row" style="margin-block-end: 1rem;">
                <a class="btn btn-secondary" href="Airplanes.aspx">Fleet &amp; Seat Layouts</a>
                <a class="btn btn-secondary" href="Flights.aspx">Add or Filter Flights</a>
                <a class="btn btn-secondary" href="Bookings.aspx">Passenger Seat Manifest</a>
            </div>
            <p class="field-hint">
                <strong>Seeded Route Coverage:</strong> Rolling 30-day departures are automatically maintained for Kingston &amp; Montego Bay (Jamaica), Miami &amp; New York (United States), Toronto (Canada), London (United Kingdom), and Bridgetown (Barbados).
            </p>
        </section>
    </div>

    <section class="panel-card">
        <h2>Next Upcoming Departures</h2>
        <p class="panel-subtitle">Showing the next 10 scheduled departures across the network.</p>
        <div tabindex="0" role="region" aria-labelledby="upcoming-flights-caption" class="table-wrapper">
            <table class="data-table" style="--label-2: 'Airplane'; --label-3: 'Origin'; --label-4: 'Destination'; --label-5: 'Departure'; --label-6: 'Fare'; --label-7: 'Seats Left';">
                <caption id="upcoming-flights-caption">Next 10 Scheduled Flights</caption>
                <thead>
                    <tr>
                        <th scope="col">Flight ID</th>
                        <th scope="col">Airplane</th>
                        <th scope="col">Origin</th>
                        <th scope="col">Destination</th>
                        <th scope="col">Departure</th>
                        <th scope="col">Fare</th>
                        <th scope="col">Seats Left</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="RptUpcomingFlights" runat="server">
                        <ItemTemplate>
                            <tr>
                                <th scope="row"><%# Eval("FlightId") %></th>
                                <td><span class="code-chip"><%# Eval("AirplaneId") %></span> &middot; <%# Eval("AirlineName") %></td>
                                <td><%# Eval("DepartureCity") %>, <%# Eval("DepartureCountry") %></td>
                                <td><%# Eval("ArrivalCity") %>, <%# Eval("ArrivalCountry") %></td>
                                <td><%# ((DateTime)Eval("DepartureDateTime")).ToString("dd MMM yyyy, HH:mm") %></td>
                                <td><%# Eval("Currency") %> <%# ((decimal)Eval("Price")).ToString("N2") %></td>
                                <td><span class="pill pill-scheduled"><%# Eval("AvailableSeats") %> / <%# Eval("SeatCapacity") %></span></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
        </div>
    </section>
</asp:Content>
