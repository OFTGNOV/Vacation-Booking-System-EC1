<%@ Page Title="Flight Bookings Manifest" Language="C#" MasterPageFile="~/Airline/Airline.Master" AutoEventWireup="true" CodeBehind="Bookings.aspx.cs" Inherits="JTBVacationBooking.Airline.BookingsPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">PASSENGER RESERVATIONS</p>
            <h1>Flight Bookings &amp; Seat Manifest</h1>
            <p>View real-time reservations created through the main JTB Vacation Booking site, REST/JSON endpoints, or SOAP web service. Cancelling a booking releases its seat immediately.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-primary" href="TestServices.aspx">Create Test Booking</a>
        </div>
    </section>

    <asp:Panel ID="StatusPanel" runat="server" Visible="false" role="status" aria-live="polite">
        <asp:Literal ID="LitStatus" runat="server" Mode="Encode" />
    </asp:Panel>

    <section class="panel-card">
        <h2>Passenger Manifest</h2>
        <p class="panel-subtitle">Search by Flight ID, Passenger Name, or Booking Reference Code.</p>

        <search class="filter-bar" aria-label="Search flight bookings">
            <div class="form-row-grid">
                <div class="field-group">
                    <label for="<%= TxtFilterFlightId.ClientID %>">Flight ID</label>
                    <asp:TextBox ID="TxtFilterFlightId" runat="server" CssClass="input-control" MaxLength="30"
                        autocorrect="off" autocapitalize="none" spellcheck="false" />
                </div>
                <div class="field-group">
                    <label for="<%= TxtFilterSearch.ClientID %>">Passenger Name or Booking Code</label>
                    <asp:TextBox ID="TxtFilterSearch" runat="server" CssClass="input-control" MaxLength="120"
                        autocorrect="off" spellcheck="false" />
                </div>
            </div>
            <div class="button-row" style="margin-block-start: 0.85rem;">
                <asp:Button ID="BtnSearch" runat="server" Text="Filter Manifest" CssClass="btn btn-primary btn-sm" OnClick="BtnSearch_Click" CausesValidation="false" />
                <asp:Button ID="BtnReset" runat="server" Text="Reset" CssClass="btn btn-secondary btn-sm" OnClick="BtnReset_Click" CausesValidation="false" />
            </div>
        </search>

        <asp:Panel ID="EmptyPanel" runat="server" Visible="false" CssClass="empty-state">
            <p><strong>No flight bookings match your filter yet.</strong></p>
            <p>Complete a reservation from the <a href="../Default.aspx">Vacation Booking Search</a> or use the <a href="TestServices.aspx">Web Service Test Console</a>.</p>
        </asp:Panel>

        <asp:Panel ID="ManifestTablePanel" runat="server">
            <div tabindex="0" role="region" aria-labelledby="bookings-table-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Flight & Route'; --label-3: 'Departure'; --label-4: 'Passenger'; --label-5: 'DOB'; --label-6: 'Seat'; --label-7: 'Status'; --label-8: 'Action';">
                    <caption id="bookings-table-caption">Passenger Reservations (<asp:Literal ID="LitBookingCount" runat="server" Text="0" />)</caption>
                    <thead>
                        <tr>
                            <th scope="col">Booking Ref</th>
                            <th scope="col">Flight &amp; Route</th>
                            <th scope="col">Departure</th>
                            <th scope="col">Passenger</th>
                            <th scope="col">Date of Birth</th>
                            <th scope="col">Seat</th>
                            <th scope="col">Status</th>
                            <th scope="col">Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="RptBookings" runat="server" OnItemCommand="RptBookings_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <th scope="row"><%# Eval("BookingCode") %></th>
                                    <td>
                                        <span class="code-chip"><%# Eval("FlightId") %></span> &middot; <%# Eval("AirplaneId") %><br />
                                        <span class="field-hint"><%# Eval("DepartureCity") %> &rarr; <%# Eval("ArrivalCity") %></span>
                                    </td>
                                    <td><%# ((DateTime)Eval("DepartureDateTime")).ToString("dd MMM yyyy, HH:mm") %></td>
                                    <td><strong><%# Eval("PassengerName") %></strong></td>
                                    <td><%# ((DateTime)Eval("PassengerDob")).ToString("yyyy-MM-dd") %></td>
                                    <td><span class="pill pill-seat"><%# Eval("SeatNumber") %></span></td>
                                    <td>
                                        <span class='pill <%# string.Equals(Convert.ToString(Eval("Status")), "Confirmed", StringComparison.OrdinalIgnoreCase) ? "pill-confirmed" : "pill-cancelled" %>'>
                                            <%# Eval("Status") %>
                                        </span>
                                    </td>
                                    <td>
                                        <asp:Button runat="server" Text="Cancel Seat" CommandName="CancelBooking" CommandArgument='<%# Eval("BookingCode") %>'
                                            CssClass="btn btn-danger btn-sm" CausesValidation="false"
                                            Visible='<%# string.Equals(Convert.ToString(Eval("Status")), "Confirmed", StringComparison.OrdinalIgnoreCase) %>' />
                                    </td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                    </tbody>
                </table>
            </div>
        </asp:Panel>
    </section>
</asp:Content>
