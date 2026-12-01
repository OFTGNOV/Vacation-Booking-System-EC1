<%@ Page Title="Cruise Dashboard" Language="C#" MasterPageFile="~/Cruise/Cruise.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="JTBVacationBooking.Cruise.CruiseDefault" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">MEMBER 4 &middot; CRUISE OPERATIONS</p>
            <h1>Cruise Admin System Overview</h1>
            <p>Manage cruise ships, room types, numbered cabins, date-range availability, guest bookings, and both REST/JSON and SOAP web service endpoints backed by SQL Server LocalDB.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-primary" href="TestServices.aspx">Run Web Service Tests</a>
            <a class="btn btn-secondary" href="Rooms.aspx">Manage Cabins</a>
        </div>
    </section>

    <asp:Panel ID="StatusPanel" runat="server" Visible="false" CssClass="status-banner status-error" role="status" aria-live="polite">
        <asp:Literal ID="LitStatus" runat="server" Mode="Encode" />
    </asp:Panel>

    <section class="kpi-grid" aria-label="Cruise Key Metrics">
        <div class="kpi-card">
            <span class="kpi-label">Active Cruise Ships</span>
            <span class="kpi-value"><asp:Literal ID="LitActiveCruises" runat="server" Text="0" /></span>
            <span class="kpi-sub">of <asp:Literal ID="LitTotalCruises" runat="server" Text="0" /> registered ships</span>
        </div>
        <div class="kpi-card">
            <span class="kpi-label">Available Cabins</span>
            <span class="kpi-value"><asp:Literal ID="LitAvailableCabins" runat="server" Text="0" /></span>
            <span class="kpi-sub">of <asp:Literal ID="LitTotalCabins" runat="server" Text="0" /> numbered cabins</span>
        </div>
        <div class="kpi-card">
            <span class="kpi-label">Confirmed Bookings</span>
            <span class="kpi-value"><asp:Literal ID="LitConfirmedBookings" runat="server" Text="0" /></span>
            <span class="kpi-sub">with assigned room numbers</span>
        </div>
        <div class="kpi-card">
            <span class="kpi-label">Room Categories</span>
            <span class="kpi-value"><asp:Literal ID="LitRoomCategories" runat="server" Text="0" /></span>
            <span class="kpi-sub">room types in catalog</span>
        </div>
    </section>

    <div class="two-col-grid">
        <section class="panel-card">
            <h2>Live Web Service Endpoints</h2>
            <p class="panel-subtitle">Connected to the main JTB Vacation Booking site and available for external clients.</p>
            <div tabindex="0" role="region" aria-labelledby="cruise-endpoints-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Method'; --label-3: 'Endpoint';">
                    <caption id="cruise-endpoints-caption">Published Cruise Web Services</caption>
                    <thead>
                        <tr>
                            <th scope="col">Operation</th>
                            <th scope="col">Method</th>
                            <th scope="col">Endpoint URL</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <th scope="row">Cruise Availability (JSON)</th>
                            <td><span class="pill pill-active">GET</span></td>
                            <td><code class="code-chip">/Cruise/Services/CruiseAvailability.ashx</code></td>
                        </tr>
                        <tr>
                            <th scope="row">Cruise Booking (JSON)</th>
                            <td><span class="pill pill-scheduled">POST</span></td>
                            <td><code class="code-chip">/Cruise/Services/CruiseBooking.ashx</code></td>
                        </tr>
                        <tr>
                            <th scope="row">SOAP Web Service &amp; WSDL</th>
                            <td><span class="pill pill-room">SOAP 1.1</span></td>
                            <td><a href="Services/CruiseWebService.asmx?WSDL" target="_blank"><code class="code-chip">/Cruise/Services/CruiseWebService.asmx?WSDL</code></a></td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </section>

        <section class="panel-card">
            <h2>Quick Portal Actions</h2>
            <p class="panel-subtitle">Jump directly to ship setup, cabin inventory, or the guest manifest.</p>
            <div class="button-row">
                <a class="btn btn-secondary" href="Cruises.aspx">Cruise Ships</a>
                <a class="btn btn-secondary" href="Rooms.aspx">Room Types &amp; Cabins</a>
                <a class="btn btn-secondary" href="Bookings.aspx">Guest Cabin Manifest</a>
            </div>
        </section>
    </div>

    <section class="panel-card">
        <h2>Fleet &amp; Cabin Inventory</h2>
        <p class="panel-subtitle">Each ship's home port, region, cabin counts, and confirmed bookings.</p>
        <div tabindex="0" role="region" aria-labelledby="fleet-caption" class="table-wrapper">
            <table class="data-table" style="--label-2: 'Cruise Line'; --label-3: 'Departure Port'; --label-4: 'Region'; --label-5: 'Cabins'; --label-6: 'Bookings'; --label-7: 'Status';">
                <caption id="fleet-caption">Cruise Fleet Summary</caption>
                <thead>
                    <tr>
                        <th scope="col">Ship</th>
                        <th scope="col">Cruise Line</th>
                        <th scope="col">Departure Port</th>
                        <th scope="col">Region</th>
                        <th scope="col">Cabins (Active / Total)</th>
                        <th scope="col">Bookings</th>
                        <th scope="col">Status</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="RptFleet" runat="server">
                        <ItemTemplate>
                            <tr>
                                <th scope="row"><%#: Eval("CruiseName") %> <span class="code-chip"><%#: Eval("CruiseId") %></span></th>
                                <td><%#: Eval("CruiseLine") %></td>
                                <td><%#: Eval("DeparturePort") %></td>
                                <td><%#: Eval("DestinationRegion") %></td>
                                <td><%# Eval("ActiveCabins") %> / <%# Eval("TotalCabins") %></td>
                                <td><%# Eval("ConfirmedBookings") %></td>
                                <td><span class='pill <%# (bool)Eval("IsActive") ? "pill-active" : "pill-inactive" %>'><%# (bool)Eval("IsActive") ? "Active" : "Inactive" %></span></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
        </div>
    </section>
</asp:Content>
