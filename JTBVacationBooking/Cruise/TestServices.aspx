<%@ Page Title="Test Cruise Web Services" Language="C#" MasterPageFile="~/Cruise/Cruise.Master" AutoEventWireup="true" CodeBehind="TestServices.aspx.cs" Inherits="JTBVacationBooking.Cruise.TestServicesPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">MEMBER 4 &middot; VERIFICATION HARNESS</p>
            <h1>Interactive Web Service Test Console</h1>
            <p>Execute live loopback HTTP requests against both the <strong>REST/JSON (<code>.ashx</code>)</strong> handlers and the <strong>SOAP 1.1 (<code>.asmx</code>)</strong> web service operations, and inspect returned room types and assigned cabin numbers.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-secondary" href="Services/CruiseWebService.asmx?WSDL" target="_blank">View Raw WSDL</a>
            <a class="btn btn-secondary" href="Bookings.aspx">View Manifest</a>
        </div>
    </section>

    <div class="two-col-grid">
        <!-- OPERATION 1: CRUISE AVAILABILITY -->
        <section class="panel-card">
            <h2>1. Cruise Availability Web Service</h2>
            <p class="panel-subtitle">Accepts <code>check_in_date</code> and <code>check_out_date</code>; returns available <code>room_type</code> options with pricing and open cabin counts.</p>

            <search aria-label="Test cruise availability web service">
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
                            <label for="<%= TxtAvailCheckIn.ClientID %>">Check-in Date (yyyy-MM-dd) *</label>
                            <asp:TextBox ID="TxtAvailCheckIn" runat="server" CssClass="input-control" TextMode="Date" />
                        </div>
                        <div class="field-group">
                            <label for="<%= TxtAvailCheckOut.ClientID %>">Check-out Date (yyyy-MM-dd) *</label>
                            <asp:TextBox ID="TxtAvailCheckOut" runat="server" CssClass="input-control" TextMode="Date" />
                        </div>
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
                    <div tabindex="0" role="region" aria-labelledby="cruise-avail-test-caption" class="table-wrapper">
                        <table class="data-table" style="--label-2: 'Room Type'; --label-3: 'Rate'; --label-4: 'Open'; --label-5: 'Action';">
                            <caption id="cruise-avail-test-caption">Returned Cruise Rooms</caption>
                            <thead>
                                <tr>
                                    <th scope="col">Cruise Ship</th>
                                    <th scope="col">Room Type</th>
                                    <th scope="col">Nightly / Total</th>
                                    <th scope="col">Open</th>
                                    <th scope="col">Action</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="RptAvailRooms" runat="server" OnItemCommand="RptAvailRooms_ItemCommand">
                                    <ItemTemplate>
                                        <tr>
                                            <th scope="row"><%#: Eval("cruise_name") %></th>
                                            <td><%#: Eval("room_type") %></td>
                                            <td><%#: Eval("currency") %> <%# ((decimal)Eval("nightly_rate")).ToString("N2") %> / <%# ((decimal)Eval("total_price")).ToString("N2") %></td>
                                            <td><span class="pill pill-available"><%# Eval("available_rooms") %></span></td>
                                            <td>
                                                <asp:Button runat="server" Text="Use Room &rarr;" CommandName="PickRoom"
                                                    CommandArgument='<%# Eval("room_type") + "|" + Eval("cruise_name") %>'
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

        <!-- OPERATION 2: BOOK CRUISE ROOM -->
        <section class="panel-card">
            <h2>2. Cruise Booking Web Service</h2>
            <p class="panel-subtitle">Accepts <code>room_type</code>, <code>name</code>, <code>check_in_date</code>, <code>check_out_date</code>, and optional <code>cruise_name</code>; assigns a unique <code>room_number</code>.</p>

            <fieldset class="form-fieldset">
                <legend>Booking Request Payload</legend>

                <div class="field-group">
                    <label>Protocol</label>
                    <asp:RadioButtonList ID="RblBookProtocol" runat="server" RepeatDirection="Horizontal" CssClass="checkbox-inline">
                        <asp:ListItem Text="REST / JSON (.ashx)" Value="JSON" Selected="True" />
                        <asp:ListItem Text="SOAP 1.1 (.asmx)" Value="SOAP" />
                    </asp:RadioButtonList>
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtBookRoomType.ClientID %>">Room Type *</label>
                        <asp:TextBox ID="TxtBookRoomType" runat="server" CssClass="input-control" MaxLength="60" Text="Ocean View" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtBookCruiseName.ClientID %>">Cruise Name (Optional)</label>
                        <asp:TextBox ID="TxtBookCruiseName" runat="server" CssClass="input-control" MaxLength="100" Text="Caribbean Explorer" />
                        <span class="field-hint">Leave blank to auto-assign any active ship.</span>
                    </div>
                </div>

                <div class="field-group">
                    <label for="<%= TxtBookGuestName.ClientID %>">Guest Full Name *</label>
                    <asp:TextBox ID="TxtBookGuestName" runat="server" CssClass="input-control" MaxLength="120" Text="Simone Daley" autocomplete="name" />
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtBookCheckIn.ClientID %>">Check-in Date (yyyy-MM-dd) *</label>
                        <asp:TextBox ID="TxtBookCheckIn" runat="server" CssClass="input-control" TextMode="Date" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtBookCheckOut.ClientID %>">Check-out Date (yyyy-MM-dd) *</label>
                        <asp:TextBox ID="TxtBookCheckOut" runat="server" CssClass="input-control" TextMode="Date" />
                    </div>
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
