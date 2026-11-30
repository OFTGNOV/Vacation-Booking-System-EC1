<%@ Page Title="Manage Flights" Language="C#" MasterPageFile="~/Airline/Airline.Master" AutoEventWireup="true" CodeBehind="Flights.aspx.cs" Inherits="JTBVacationBooking.Airline.FlightsPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">FLIGHT SCHEDULING</p>
            <h1>Flight Schedule &amp; Fares</h1>
            <p>Create, edit, filter, or cancel scheduled flights in <code>dbo.Flights</code>. Only active scheduled flights with open seats are returned by the availability web service.</p>
        </div>
    </section>

    <asp:Panel ID="StatusPanel" runat="server" Visible="false" role="status" aria-live="polite">
        <asp:Literal ID="LitStatus" runat="server" Mode="Encode" />
    </asp:Panel>

    <div class="split-grid">
        <section class="panel-card">
            <h2><asp:Literal ID="LitFormHeading" runat="server" Text="Schedule New Flight" /></h2>
            <p class="panel-subtitle">Assign an active airplane, route, departure timestamp, and per-adult fare.</p>

            <asp:HiddenField ID="HfEditMode" runat="server" Value="new" />

            <fieldset class="form-fieldset">
                <legend>Flight &amp; Aircraft</legend>

                <div class="field-group">
                    <label for="<%= TxtFlightId.ClientID %>">Flight ID *</label>
                    <asp:TextBox ID="TxtFlightId" runat="server" CssClass="input-control" MaxLength="30"
                        autocorrect="off" autocapitalize="none" spellcheck="false" />
                    <span class="field-hint">Example: <code>JM-KIN-20261215-3</code></span>
                </div>

                <div class="field-group">
                    <label for="<%= DdlAirplane.ClientID %>">Assigned Airplane *</label>
                    <asp:DropDownList ID="DdlAirplane" runat="server" CssClass="input-control" />
                </div>
            </fieldset>

            <fieldset class="form-fieldset">
                <legend>Route, Schedule &amp; Fare</legend>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtDepCountry.ClientID %>">Departure Country *</label>
                        <asp:TextBox ID="TxtDepCountry" runat="server" CssClass="input-control" MaxLength="80" Text="Jamaica" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtDepCity.ClientID %>">Departure City *</label>
                        <asp:TextBox ID="TxtDepCity" runat="server" CssClass="input-control" MaxLength="80" Text="Kingston" />
                    </div>
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtArrCountry.ClientID %>">Arrival Country *</label>
                        <asp:TextBox ID="TxtArrCountry" runat="server" CssClass="input-control" MaxLength="80" Text="United States" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtArrCity.ClientID %>">Arrival City *</label>
                        <asp:TextBox ID="TxtArrCity" runat="server" CssClass="input-control" MaxLength="80" Text="Miami" />
                    </div>
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtDepDate.ClientID %>">Departure Date *</label>
                        <asp:TextBox ID="TxtDepDate" runat="server" CssClass="input-control" TextMode="Date" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtDepTime.ClientID %>">Departure Time (HH:mm) *</label>
                        <asp:TextBox ID="TxtDepTime" runat="server" CssClass="input-control" TextMode="Time" Text="11:30" />
                    </div>
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtPrice.ClientID %>">Ticket Price (USD) *</label>
                        <asp:TextBox ID="TxtPrice" runat="server" CssClass="input-control" Text="315.00"
                            autocorrect="off" autocapitalize="none" spellcheck="false" />
                    </div>
                    <div class="field-group">
                        <label for="<%= DdlStatus.ClientID %>">Status *</label>
                        <asp:DropDownList ID="DdlStatus" runat="server" CssClass="input-control">
                            <asp:ListItem Text="Scheduled" Value="Scheduled" Selected="True" />
                            <asp:ListItem Text="Cancelled" Value="Cancelled" />
                        </asp:DropDownList>
                    </div>
                </div>
            </fieldset>

            <div class="button-row">
                <asp:Button ID="BtnSaveFlight" runat="server" Text="Save Flight" CssClass="btn btn-primary" OnClick="BtnSaveFlight_Click" />
                <asp:Button ID="BtnResetFlight" runat="server" Text="Clear / New" CssClass="btn btn-secondary" OnClick="BtnResetFlight_Click" CausesValidation="false" />
            </div>
        </section>

        <section class="panel-card">
            <h2>Scheduled Flights Directory</h2>
            <p class="panel-subtitle">Filter by origin country, city, or travel date (showing up to 120 matching flights).</p>

            <search class="filter-bar" aria-label="Filter scheduled flights">
                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= FilterCountry.ClientID %>">Origin Country</label>
                        <asp:TextBox ID="FilterCountry" runat="server" CssClass="input-control" MaxLength="80" />
                    </div>
                    <div class="field-group">
                        <label for="<%= FilterCity.ClientID %>">Origin City</label>
                        <asp:TextBox ID="FilterCity" runat="server" CssClass="input-control" MaxLength="80" />
                    </div>
                    <div class="field-group">
                        <label for="<%= FilterDate.ClientID %>">Departure Date</label>
                        <asp:TextBox ID="FilterDate" runat="server" CssClass="input-control" TextMode="Date" />
                    </div>
                </div>
                <div class="button-row" style="margin-block-start: 0.85rem;">
                    <asp:Button ID="BtnFilter" runat="server" Text="Apply Filter" CssClass="btn btn-primary btn-sm" OnClick="BtnFilter_Click" CausesValidation="false" />
                    <asp:Button ID="BtnClearFilter" runat="server" Text="Show Today's Flights" CssClass="btn btn-secondary btn-sm" OnClick="BtnClearFilter_Click" CausesValidation="false" />
                    <asp:Button ID="BtnShowAllUpcoming" runat="server" Text="Show All Upcoming" CssClass="btn btn-secondary btn-sm" OnClick="BtnShowAllUpcoming_Click" CausesValidation="false" />
                </div>
            </search>

            <div tabindex="0" role="region" aria-labelledby="flights-table-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Aircraft'; --label-3: 'Route'; --label-4: 'Departure'; --label-5: 'Fare'; --label-6: 'Seats'; --label-7: 'Status'; --label-8: 'Actions';">
                    <caption id="flights-table-caption">Matching Flights (<asp:Literal ID="LitFlightCount" runat="server" Text="0" />)</caption>
                    <thead>
                        <tr>
                            <th scope="col">Flight ID</th>
                            <th scope="col">Aircraft</th>
                            <th scope="col">Route</th>
                            <th scope="col">Departure</th>
                            <th scope="col">Fare</th>
                            <th scope="col">Seats</th>
                            <th scope="col">Status</th>
                            <th scope="col">Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="RptFlights" runat="server" OnItemCommand="RptFlights_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <th scope="row"><%# Eval("FlightId") %></th>
                                    <td><span class="code-chip"><%# Eval("AirplaneId") %></span><br /><span class="field-hint"><%# Eval("AirlineName") %></span></td>
                                    <td><%# Eval("DepartureCity") %>, <%# Eval("DepartureCountry") %> &rarr; <%# Eval("ArrivalCity") %>, <%# Eval("ArrivalCountry") %></td>
                                    <td><%# ((DateTime)Eval("DepartureDateTime")).ToString("yyyy-MM-dd HH:mm") %></td>
                                    <td><%# Eval("Currency") %> <%# ((decimal)Eval("Price")).ToString("N2") %></td>
                                    <td><strong><%# Eval("BookedSeats") %></strong> / <%# Eval("SeatCapacity") %> booked</td>
                                    <td>
                                        <span class='pill <%# string.Equals(Convert.ToString(Eval("Status")), "Scheduled", StringComparison.OrdinalIgnoreCase) ? "pill-scheduled" : "pill-cancelled" %>'>
                                            <%# Eval("Status") %>
                                        </span>
                                    </td>
                                    <td>
                                        <div class="button-row">
                                            <asp:Button runat="server" Text="Edit" CommandName="EditFlight" CommandArgument='<%# Eval("FlightId") %>'
                                                CssClass="btn btn-secondary btn-sm" CausesValidation="false" />
                                            <asp:Button runat="server" Text="Delete" CommandName="DeleteFlight" CommandArgument='<%# Eval("FlightId") %>'
                                                CssClass="btn btn-danger btn-sm" CausesValidation="false" />
                                        </div>
                                    </td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                    </tbody>
                </table>
            </div>
        </section>
    </div>
</asp:Content>
