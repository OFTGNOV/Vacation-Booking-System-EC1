<%@ Page Title="Test Airline Web Services" Language="C#" MasterPageFile="~/Airline/Airline.Master" AutoEventWireup="true" CodeBehind="TestServices.aspx.cs" Inherits="JTBVacationBooking.Airline.TestServicesPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">MEMBER 3 &middot; VERIFICATION HARNESS</p>
            <h1>Interactive Web Service Test Console</h1>
            <p>Execute real loopback HTTP requests against both the <strong>REST/JSON (<code>.ashx</code>)</strong> handlers and the <strong>SOAP 1.1 (<code>.asmx</code>)</strong> web service operations, and inspect live payloads and seat assignments.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-secondary" href="Services/AirlineWebService.asmx?WSDL" target="_blank">View Raw WSDL</a>
            <a class="btn btn-secondary" href="Bookings.aspx">View Manifest</a>
        </div>
    </section>

    <div class="two-col-grid">
        <!-- OPERATION 1: RETRIEVE AVAILABLE FLIGHTS -->
        <section class="panel-card">
            <h2>1. Available Flights Web Service</h2>
            <p class="panel-subtitle">Accepts <code>country</code>, <code>city</code>, and <code>date</code>; returns <code>airplane_id</code>, <code>flight_id</code>, <code>departure_date_time</code>, and <code>price</code>.</p>

            <search aria-label="Test flight availability web service">
                <fieldset class="form-fieldset">
                    <legend>Availability Request Parameters</legend>

                    <div class="field-group">
                        <label>Protocol</label>
                        <asp:RadioButtonList ID="RblAvailProtocol" runat="server" RepeatDirection="Horizontal" CssClass="checkbox-inline">
                            <asp:ListItem Text="REST / JSON (.ashx)" Value="JSON" Selected="True" />
                            <asp:ListItem Text="SOAP 1.1 (.asmx)" Value="SOAP" />
                        </asp:RadioButtonList>
                    </div>

                    <div class="form-row-grid">
                        <div class="field-group">
                            <label for="<%= TxtAvailCountry.ClientID %>">Country *</label>
                            <asp:TextBox ID="TxtAvailCountry" runat="server" CssClass="input-control" Text="Jamaica" />
                        </div>
                        <div class="field-group">
                            <label for="<%= TxtAvailCity.ClientID %>">City *</label>
                            <asp:TextBox ID="TxtAvailCity" runat="server" CssClass="input-control" Text="Kingston" />
                        </div>
                    </div>

                    <div class="field-group">
                        <label for="<%= TxtAvailDate.ClientID %>">Departure Date (yyyy-MM-dd) *</label>
                        <asp:TextBox ID="TxtAvailDate" runat="server" CssClass="input-control" TextMode="Date" />
                    </div>
                </fieldset>

                <div class="button-row">
                    <asp:Button ID="BtnTestAvailability" runat="server" Text="Invoke Availability Service" CssClass="btn btn-primary" OnClick="BtnTestAvailability_Click" CausesValidation="false" />
                </div>
            </search>

            <asp:Panel ID="PnlAvailResult" runat="server" Visible="false" style="margin-block-start: 1.25rem;" role="status" aria-live="polite">
                <div class="status-banner status-info">
                    <asp:Literal ID="LitAvailSummary" runat="server" Mode="Encode" />
                </div>

                <asp:Panel ID="PnlAvailParsedTable" runat="server" Visible="false" style="margin-block-end: 1rem;">
                    <div tabindex="0" role="region" aria-labelledby="avail-test-caption" class="table-wrapper">
                        <table class="data-table" style="--label-2: 'Airplane'; --label-3: 'Departure'; --label-4: 'Price'; --label-5: 'Action';">
                            <caption id="avail-test-caption">Returned Flights</caption>
                            <thead>
                                <tr>
                                    <th scope="col">Flight ID</th>
                                    <th scope="col">Airplane</th>
                                    <th scope="col">Departure</th>
                                    <th scope="col">Price</th>
                                    <th scope="col">Action</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="RptAvailFlights" runat="server" OnItemCommand="RptAvailFlights_ItemCommand">
                                    <ItemTemplate>
                                        <tr>
                                            <th scope="row"><%# Eval("flight_id") %></th>
                                            <td><%# Eval("airplane_id") %></td>
                                            <td><%# Eval("departure_date_time") %></td>
                                            <td><%# Eval("currency") %> <%# ((decimal)Eval("price")).ToString("N2") %></td>
                                            <td>
                                                <asp:Button runat="server" Text="Use Flight ID &rarr;" CommandName="PickFlight" CommandArgument='<%# Eval("flight_id") %>'
                                                    CssClass="btn btn-secondary btn-sm" CausesValidation="false" />
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>
                </asp:Panel>

                <h3>Raw Service Payload</h3>
                <pre class="raw-output"><asp:Literal ID="LitAvailRaw" runat="server" Mode="Encode" /></pre>
            </asp:Panel>
        </section>

        <!-- OPERATION 2: BOOK FLIGHT & ASSIGN SEAT -->
        <section class="panel-card">
            <h2>2. Flight Booking Web Service</h2>
            <p class="panel-subtitle">Accepts <code>flight_id</code>, passenger <code>name</code>, and <code>dob</code>; creates a persistent booking and assigns a unique <code>seat_number</code>.</p>

            <fieldset class="form-fieldset">
                <legend>Booking Request Payload</legend>

                <div class="field-group">
                    <label>Protocol</label>
                    <asp:RadioButtonList ID="RblBookProtocol" runat="server" RepeatDirection="Horizontal" CssClass="checkbox-inline">
                        <asp:ListItem Text="REST / JSON (.ashx)" Value="JSON" Selected="True" />
                        <asp:ListItem Text="SOAP 1.1 (.asmx)" Value="SOAP" />
                    </asp:RadioButtonList>
                </div>

                <div class="field-group">
                    <label for="<%= TxtBookFlightId.ClientID %>">Flight ID *</label>
                    <asp:TextBox ID="TxtBookFlightId" runat="server" CssClass="input-control" MaxLength="30"
                        autocorrect="off" autocapitalize="none" spellcheck="false" />
                </div>

                <div class="field-group">
                    <label for="<%= TxtBookPassengerName.ClientID %>">Passenger Full Name *</label>
                    <asp:TextBox ID="TxtBookPassengerName" runat="server" CssClass="input-control" MaxLength="120" Text="Marlon Brown" autocomplete="name" />
                </div>

                <div class="field-group">
                    <label for="<%= TxtBookDob.ClientID %>">Date of Birth (yyyy-MM-dd) *</label>
                    <asp:TextBox ID="TxtBookDob" runat="server" CssClass="input-control" TextMode="Date" Text="1997-08-19" />
                </div>
            </fieldset>

            <div class="button-row">
                <asp:Button ID="BtnTestBooking" runat="server" Text="Invoke Booking Service" CssClass="btn btn-primary" OnClick="BtnTestBooking_Click" CausesValidation="false" />
            </div>

            <asp:Panel ID="PnlBookResult" runat="server" Visible="false" style="margin-block-start: 1.25rem;" role="status" aria-live="polite">
                <asp:Panel ID="PnlBookBanner" runat="server" CssClass="status-banner status-info">
                    <asp:Literal ID="LitBookSummary" runat="server" Mode="Encode" />
                </asp:Panel>

                <h3>Raw Service Payload</h3>
                <pre class="raw-output"><asp:Literal ID="LitBookRaw" runat="server" Mode="Encode" /></pre>
            </asp:Panel>
        </section>
    </div>
</asp:Content>
