<%@ Page Title="Room Types &amp; Cabins" Language="C#" MasterPageFile="~/Cruise/Cruise.Master" AutoEventWireup="true" CodeBehind="Rooms.aspx.cs" Inherits="JTBVacationBooking.Cruise.RoomsPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">CABIN INVENTORY &amp; AVAILABILITY</p>
            <h1>Room Types, Cabins &amp; Date Inspector</h1>
            <p>Manage 3NF room categories in <code>dbo.RoomTypes</code>, register or batch-generate numbered cabins in <code>dbo.CruiseRooms</code>, and inspect live date-range availability.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-secondary" href="Cruises.aspx">Manage Ships</a>
            <a class="btn btn-primary" href="TestServices.aspx">Test Web Services</a>
        </div>
    </section>

    <asp:Panel ID="StatusPanel" runat="server" Visible="false" role="status" aria-live="polite">
        <asp:Literal ID="LitStatus" runat="server" Mode="Encode" />
    </asp:Panel>

    <!-- SECTION 1: ROOM TYPES CATALOG -->
    <div class="split-grid" style="margin-block-end: 1.5rem;">
        <section class="panel-card">
            <h2><asp:Literal ID="LitRoomTypeHeading" runat="server" Text="Add Room Category" /></h2>
            <p class="panel-subtitle">Define standard cabin tiers shared across the fleet.</p>

            <asp:HiddenField ID="HfRoomTypeMode" runat="server" Value="new" />

            <fieldset class="form-fieldset">
                <legend>Room Type Details</legend>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtRoomTypeId.ClientID %>">Room Type ID *</label>
                        <asp:TextBox ID="TxtRoomTypeId" runat="server" CssClass="input-control" MaxLength="20"
                            autocorrect="off" autocapitalize="none" spellcheck="false" />
                        <span class="field-hint">e.g. <code>RT-PEN</code></span>
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtTypeName.ClientID %>">Category Name *</label>
                        <asp:TextBox ID="TxtTypeName" runat="server" CssClass="input-control" MaxLength="60" />
                        <span class="field-hint">e.g. Penthouse</span>
                    </div>
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtMaxOccupancy.ClientID %>">Max Guests (1&ndash;10) *</label>
                        <asp:TextBox ID="TxtMaxOccupancy" runat="server" CssClass="input-control" TextMode="Number" Text="2" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtDefaultRate.ClientID %>">Default Rate / Night (USD) *</label>
                        <asp:TextBox ID="TxtDefaultRate" runat="server" CssClass="input-control" Text="185.00" />
                    </div>
                </div>

                <div class="field-group">
                    <label for="<%= TxtDescription.ClientID %>">Description *</label>
                    <asp:TextBox ID="TxtDescription" runat="server" CssClass="input-control" MaxLength="240" />
                </div>
            </fieldset>

            <div class="button-row">
                <asp:Button ID="BtnSaveRoomType" runat="server" Text="Save Room Type" CssClass="btn btn-primary" OnClick="BtnSaveRoomType_Click" CausesValidation="false" />
                <asp:Button ID="BtnResetRoomType" runat="server" Text="Clear / New" CssClass="btn btn-secondary" OnClick="BtnResetRoomType_Click" CausesValidation="false" />
            </div>
        </section>

        <section class="panel-card">
            <h2>Room Types Catalog</h2>
            <p class="panel-subtitle">Categories without assigned cabins can be deleted.</p>

            <div tabindex="0" role="region" aria-labelledby="roomtypes-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Category'; --label-3: 'Max Guests'; --label-4: 'Default Rate'; --label-5: 'Cabins'; --label-6: 'Actions';">
                    <caption id="roomtypes-caption">Registered Room Types (<asp:Literal ID="LitRoomTypeCount" runat="server" Text="0" />)</caption>
                    <thead>
                        <tr>
                            <th scope="col">Type ID</th>
                            <th scope="col">Category &amp; Description</th>
                            <th scope="col">Max Guests</th>
                            <th scope="col">Default Rate</th>
                            <th scope="col">Cabins</th>
                            <th scope="col">Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="RptRoomTypes" runat="server" OnItemCommand="RptRoomTypes_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <th scope="row"><%#: Eval("RoomTypeId") %></th>
                                    <td>
                                        <strong><%#: Eval("TypeName") %></strong><br />
                                        <span class="field-hint"><%#: Eval("Description") %></span>
                                    </td>
                                    <td>Up to <%# Eval("MaxOccupancy") %></td>
                                    <td><%#: Eval("Currency") %> <%# ((decimal)Eval("DefaultNightlyRate")).ToString("N2") %></td>
                                    <td><strong><%# Eval("CabinCount") %></strong></td>
                                    <td>
                                        <div class="button-row">
                                            <asp:Button runat="server" Text="Edit" CommandName="EditRoomType" CommandArgument='<%# Eval("RoomTypeId") %>'
                                                CssClass="btn btn-secondary btn-sm" CausesValidation="false" />
                                            <asp:Button runat="server" Text="Delete" CommandName="DeleteRoomType" CommandArgument='<%# Eval("RoomTypeId") %>'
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

    <!-- SECTION 2: CABINS & DATE-RANGE AVAILABILITY -->
    <div class="split-grid">
        <div>
            <section class="panel-card">
                <h2><asp:Literal ID="LitCabinHeading" runat="server" Text="Register Single Cabin" /></h2>
                <p class="panel-subtitle">Add or edit an individual numbered cabin and its nightly rate.</p>

                <asp:HiddenField ID="HfCabinMode" runat="server" Value="new" />
                <asp:HiddenField ID="HfEditRoomId" runat="server" Value="0" />

                <fieldset class="form-fieldset">
                    <legend>Cabin Specification</legend>

                    <div class="field-group">
                        <label for="<%= DdlCabinCruise.ClientID %>">Cruise Ship *</label>
                        <asp:DropDownList ID="DdlCabinCruise" runat="server" CssClass="input-control" />
                    </div>

                    <div class="field-group">
                        <label for="<%= DdlCabinRoomType.ClientID %>">Room Category *</label>
                        <asp:DropDownList ID="DdlCabinRoomType" runat="server" CssClass="input-control" />
                    </div>

                    <div class="form-row-grid">
                        <div class="field-group">
                            <label for="<%= TxtRoomNumber.ClientID %>">Room Number *</label>
                            <asp:TextBox ID="TxtRoomNumber" runat="server" CssClass="input-control" MaxLength="15"
                                autocorrect="off" autocapitalize="none" spellcheck="false" />
                        </div>
                        <div class="field-group">
                            <label for="<%= TxtDeckNumber.ClientID %>">Deck (1&ndash;20) *</label>
                            <asp:TextBox ID="TxtDeckNumber" runat="server" CssClass="input-control" TextMode="Number" Text="3" />
                        </div>
                    </div>

                    <div class="field-group">
                        <label for="<%= TxtCabinRate.ClientID %>">Nightly Rate (USD) *</label>
                        <asp:TextBox ID="TxtCabinRate" runat="server" CssClass="input-control" Text="195.00" />
                    </div>

                    <label class="checkbox-inline" for="<%= ChkCabinAvailable.ClientID %>">
                        <asp:CheckBox ID="ChkCabinAvailable" runat="server" Checked="true" />
                        <span>Available for guest bookings (uncheck for Maintenance)</span>
                    </label>
                </fieldset>

                <div class="button-row">
                    <asp:Button ID="BtnSaveCabin" runat="server" Text="Save Cabin" CssClass="btn btn-primary" OnClick="BtnSaveCabin_Click" CausesValidation="false" />
                    <asp:Button ID="BtnResetCabin" runat="server" Text="Clear / New" CssClass="btn btn-secondary" OnClick="BtnResetCabin_Click" CausesValidation="false" />
                </div>
            </section>

            <section class="panel-card">
                <h2>Batch Deck Cabin Generator</h2>
                <p class="panel-subtitle">Quickly create sequential numbered cabins (e.g. 601&ndash;604) in one atomic transaction.</p>

                <fieldset class="form-fieldset">
                    <legend>Batch Range Parameters</legend>

                    <div class="field-group">
                        <label for="<%= DdlBatchCruise.ClientID %>">Cruise Ship *</label>
                        <asp:DropDownList ID="DdlBatchCruise" runat="server" CssClass="input-control" />
                    </div>

                    <div class="field-group">
                        <label for="<%= DdlBatchRoomType.ClientID %>">Room Category *</label>
                        <asp:DropDownList ID="DdlBatchRoomType" runat="server" CssClass="input-control" />
                    </div>

                    <div class="form-row-grid">
                        <div class="field-group">
                            <label for="<%= TxtBatchDeck.ClientID %>">Deck *</label>
                            <asp:TextBox ID="TxtBatchDeck" runat="server" CssClass="input-control" TextMode="Number" Text="6" />
                        </div>
                        <div class="field-group">
                            <label for="<%= TxtBatchStartNumber.ClientID %>">Start Room # *</label>
                            <asp:TextBox ID="TxtBatchStartNumber" runat="server" CssClass="input-control" TextMode="Number" Text="601" />
                        </div>
                    </div>

                    <div class="form-row-grid">
                        <div class="field-group">
                            <label for="<%= TxtBatchCount.ClientID %>">Cabin Count (1&ndash;50) *</label>
                            <asp:TextBox ID="TxtBatchCount" runat="server" CssClass="input-control" TextMode="Number" Text="3" />
                        </div>
                        <div class="field-group">
                            <label for="<%= TxtBatchRate.ClientID %>">Nightly Rate (USD) *</label>
                            <asp:TextBox ID="TxtBatchRate" runat="server" CssClass="input-control" Text="265.00" />
                        </div>
                    </div>
                </fieldset>

                <div class="button-row">
                    <asp:Button ID="BtnBatchCreate" runat="server" Text="Generate Cabins" CssClass="btn btn-secondary" OnClick="BtnBatchCreate_Click" CausesValidation="false" />
                </div>
            </section>
        </div>

        <section class="panel-card">
            <h2>Cabin Directory &amp; Date-Range Availability Inspector</h2>
            <p class="panel-subtitle">Filter cabins by ship/type and enter Check-in &amp; Check-out dates to verify live date-overlap status.</p>

            <search class="filter-bar" aria-label="Filter cabins and inspect date availability">
                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= DdlFilterShip.ClientID %>">Ship</label>
                        <asp:DropDownList ID="DdlFilterShip" runat="server" CssClass="input-control" />
                    </div>
                    <div class="field-group">
                        <label for="<%= DdlFilterType.ClientID %>">Room Type</label>
                        <asp:DropDownList ID="DdlFilterType" runat="server" CssClass="input-control" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtCheckInInspect.ClientID %>">Check-in Date</label>
                        <asp:TextBox ID="TxtCheckInInspect" runat="server" CssClass="input-control" TextMode="Date" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtCheckOutInspect.ClientID %>">Check-out Date</label>
                        <asp:TextBox ID="TxtCheckOutInspect" runat="server" CssClass="input-control" TextMode="Date" />
                    </div>
                </div>
                <div class="button-row" style="margin-block-start: 0.85rem;">
                    <asp:Button ID="BtnInspectCabins" runat="server" Text="Check Availability" CssClass="btn btn-primary btn-sm" OnClick="BtnInspectCabins_Click" CausesValidation="false" />
                    <asp:Button ID="BtnClearInspect" runat="server" Text="Reset Filter" CssClass="btn btn-secondary btn-sm" OnClick="BtnClearInspect_Click" CausesValidation="false" />
                </div>
            </search>

            <div tabindex="0" role="region" aria-labelledby="cabins-table-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Ship'; --label-3: 'Category'; --label-4: 'Deck'; --label-5: 'Rate'; --label-6: 'Status'; --label-7: 'Actions';">
                    <caption id="cabins-table-caption">Numbered Cabins (<asp:Literal ID="LitCabinCount" runat="server" Text="0" />)</caption>
                    <thead>
                        <tr>
                            <th scope="col">Room #</th>
                            <th scope="col">Cruise Ship</th>
                            <th scope="col">Category</th>
                            <th scope="col">Deck</th>
                            <th scope="col">Rate / Night</th>
                            <th scope="col">Availability</th>
                            <th scope="col">Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="RptCabins" runat="server" OnItemCommand="RptCabins_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <th scope="row"><span class="pill pill-room"><%#: Eval("RoomNumber") %></span></th>
                                    <td><%#: Eval("CruiseName") %> <span class="code-chip"><%#: Eval("CruiseId") %></span></td>
                                    <td><%#: Eval("RoomTypeName") %></td>
                                    <td>Deck <%# Eval("DeckNumber") %></td>
                                    <td><%#: Eval("Currency") %> <%# ((decimal)Eval("NightlyRate")).ToString("N2") %></td>
                                    <td>
                                        <span class='pill <%# GetAvailabilityPillClass(Eval("AvailabilityStatus")) %>'>
                                            <%#: Eval("AvailabilityStatus") %>
                                        </span>
                                    </td>
                                    <td>
                                        <div class="button-row">
                                            <asp:Button runat="server" Text="Edit" CommandName="EditCabin" CommandArgument='<%# Eval("RoomId") %>'
                                                CssClass="btn btn-secondary btn-sm" CausesValidation="false" />
                                            <asp:Button runat="server" Text='<%# (bool)Eval("IsAvailable") ? "Maintenance" : "Activate" %>'
                                                CommandName="ToggleCabin" CommandArgument='<%# Eval("RoomId") %>'
                                                CssClass="btn btn-secondary btn-sm" CausesValidation="false" />
                                            <asp:Button runat="server" Text="Delete" CommandName="DeleteCabin" CommandArgument='<%# Eval("RoomId") %>'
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
