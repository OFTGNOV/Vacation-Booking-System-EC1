<%@ Page Title="Guest Cabin Manifest" Language="C#" MasterPageFile="~/Cruise/Cruise.Master" AutoEventWireup="true" CodeBehind="Bookings.aspx.cs" Inherits="JTBVacationBooking.Cruise.BookingsPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">GUEST RESERVATIONS</p>
            <h1>Cruise Bookings &amp; Cabin Manifest</h1>
            <p>View real-time cabin reservations created through the main JTB Vacation Booking site, REST/JSON endpoints, or SOAP web service. Cancelling a booking releases its cabin dates immediately.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-primary" href="TestServices.aspx">Create Test Booking</a>
        </div>
    </section>

    <asp:Panel ID="StatusPanel" runat="server" Visible="false" role="status" aria-live="polite">
        <asp:Literal ID="LitStatus" runat="server" Mode="Encode" />
    </asp:Panel>

    <section class="panel-card">
        <h2>Guest Cabin Manifest</h2>
        <p class="panel-subtitle">Filter by Cruise Ship, Room Category, Guest Name, Room Number, or Booking Reference Code.</p>

        <search class="filter-bar" aria-label="Search cruise bookings">
            <div class="form-row-grid">
                <div class="field-group">
                    <label for="<%= DdlFilterCruise.ClientID %>">Cruise Ship</label>
                    <asp:DropDownList ID="DdlFilterCruise" runat="server" CssClass="input-control" />
                </div>
                <div class="field-group">
                    <label for="<%= DdlFilterRoomType.ClientID %>">Room Category</label>
                    <asp:DropDownList ID="DdlFilterRoomType" runat="server" CssClass="input-control" />
                </div>
                <div class="field-group">
                    <label for="<%= TxtFilterSearch.ClientID %>">Guest Name, Room # or Booking Ref</label>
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
            <p><strong>No cruise bookings match your filter yet.</strong></p>
            <p>Complete a reservation from the <a href="../Default.aspx">Vacation Booking Search</a> or use the <a href="TestServices.aspx">Web Service Test Console</a>.</p>
        </asp:Panel>

        <asp:Panel ID="ManifestTablePanel" runat="server">
            <div tabindex="0" role="region" aria-labelledby="cruise-bookings-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Cruise &amp; Type'; --label-3: 'Stay Window'; --label-4: 'Guest'; --label-5: 'Room'; --label-6: 'Total Fare'; --label-7: 'Status'; --label-8: 'Action';">
                    <caption id="cruise-bookings-caption">Guest Cabin Reservations (<asp:Literal ID="LitBookingCount" runat="server" Text="0" />)</caption>
                    <thead>
                        <tr>
                            <th scope="col">Booking Ref</th>
                            <th scope="col">Cruise &amp; Room Type</th>
                            <th scope="col">Stay Window</th>
                            <th scope="col">Guest</th>
                            <th scope="col">Room</th>
                            <th scope="col">Total Fare</th>
                            <th scope="col">Status</th>
                            <th scope="col">Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="RptBookings" runat="server" OnItemCommand="RptBookings_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <th scope="row"><%#: Eval("BookingCode") %></th>
                                    <td>
                                        <strong><%#: Eval("CruiseName") %></strong><br />
                                        <span class="field-hint"><%#: Eval("RoomTypeName") %> &middot; Deck <%# Eval("DeckNumber") %></span>
                                    </td>
                                    <td>
                                        <%# ((DateTime)Eval("CheckInDate")).ToString("dd MMM yyyy") %> &rarr; <%# ((DateTime)Eval("CheckOutDate")).ToString("dd MMM yyyy") %><br />
                                        <span class="field-hint"><%# Eval("Nights") %> night(s)</span>
                                    </td>
                                    <td><strong><%#: Eval("GuestName") %></strong></td>
                                    <td><span class="pill pill-room"><%#: Eval("RoomNumber") %></span></td>
                                    <td><%#: Eval("Currency") %> <%# ((decimal)Eval("TotalPrice")).ToString("N2") %></td>
                                    <td>
                                        <span class='pill <%# string.Equals(Convert.ToString(Eval("Status")), "Confirmed", StringComparison.OrdinalIgnoreCase) ? "pill-confirmed" : "pill-cancelled" %>'>
                                            <%#: Eval("Status") %>
                                        </span>
                                    </td>
                                    <td>
                                        <asp:Button runat="server" Text="Cancel Room" CommandName="CancelBooking" CommandArgument='<%# Eval("BookingCode") %>'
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
