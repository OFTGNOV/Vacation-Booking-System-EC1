<%@ Page Title="Manage Airplanes" Language="C#" MasterPageFile="~/Airline/Airline.Master" AutoEventWireup="true" CodeBehind="Airplanes.aspx.cs" Inherits="JTBVacationBooking.Airline.AirplanesPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">FLEET CONFIGURATION</p>
            <h1>Airplanes &amp; Seat Capacity</h1>
            <p>Register aircraft, configure row and column seat geometry (columns A&ndash;F), and manage active status in <code>dbo.Airplanes</code>.</p>
        </div>
    </section>

    <asp:Panel ID="StatusPanel" runat="server" Visible="false" role="status" aria-live="polite">
        <asp:Literal ID="LitStatus" runat="server" Mode="Encode" />
    </asp:Panel>

    <div class="split-grid">
        <section class="panel-card">
            <h2><asp:Literal ID="LitFormHeading" runat="server" Text="Register New Airplane" /></h2>
            <p class="panel-subtitle">Total seat capacity is computed automatically as <code>SeatRows &times; SeatsPerRow</code>.</p>

            <asp:HiddenField ID="HfEditMode" runat="server" Value="new" />

            <fieldset class="form-fieldset">
                <legend>Aircraft Identity &amp; Layout</legend>

                <div class="field-group">
                    <label for="<%= TxtAirplaneId.ClientID %>">Airplane ID *</label>
                    <asp:TextBox ID="TxtAirplaneId" runat="server" CssClass="input-control" MaxLength="20"
                        autocorrect="off" autocapitalize="none" spellcheck="false" />
                    <span class="field-hint">2&ndash;20 characters (e.g. <code>AP-737-07</code>).</span>
                </div>

                <div class="field-group">
                    <label for="<%= TxtAirlineName.ClientID %>">Airline Name *</label>
                    <asp:TextBox ID="TxtAirlineName" runat="server" CssClass="input-control" MaxLength="100" />
                </div>

                <div class="field-group">
                    <label for="<%= TxtModel.ClientID %>">Aircraft Model *</label>
                    <asp:TextBox ID="TxtModel" runat="server" CssClass="input-control" MaxLength="80" />
                    <span class="field-hint">Example: Boeing 737-800 or Airbus A321neo.</span>
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtSeatRows.ClientID %>">Seat Rows (1&ndash;60) *</label>
                        <asp:TextBox ID="TxtSeatRows" runat="server" CssClass="input-control" TextMode="Number" Text="24" />
                    </div>
                    <div class="field-group">
                        <label for="<%= DdlSeatsPerRow.ClientID %>">Seats / Row (A&ndash;F) *</label>
                        <asp:DropDownList ID="DdlSeatsPerRow" runat="server" CssClass="input-control">
                            <asp:ListItem Text="2 seats (A-B)" Value="2" />
                            <asp:ListItem Text="4 seats (A-D)" Value="4" />
                            <asp:ListItem Text="5 seats (A-E)" Value="5" />
                            <asp:ListItem Text="6 seats (A-F)" Value="6" Selected="True" />
                        </asp:DropDownList>
                    </div>
                </div>

                <label class="checkbox-inline" for="<%= ChkIsActive.ClientID %>">
                    <asp:CheckBox ID="ChkIsActive" runat="server" Checked="true" />
                    <span>Active for flight scheduling &amp; bookings</span>
                </label>
            </fieldset>

            <div class="button-row">
                <asp:Button ID="BtnSaveAirplane" runat="server" Text="Save Airplane" CssClass="btn btn-primary" OnClick="BtnSaveAirplane_Click" />
                <asp:Button ID="BtnResetForm" runat="server" Text="Clear / New" CssClass="btn btn-secondary" OnClick="BtnResetForm_Click" CausesValidation="false" />
            </div>
        </section>

        <section class="panel-card">
            <h2>Registered Fleet</h2>
            <p class="panel-subtitle">Select Edit to update aircraft capacity or active state. Aircraft without flights can be deleted.</p>

            <div tabindex="0" role="region" aria-labelledby="fleet-table-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Airline'; --label-3: 'Model'; --label-4: 'Layout'; --label-5: 'Capacity'; --label-6: 'Status'; --label-7: 'Actions';">
                    <caption id="fleet-table-caption">Airline Fleet Directory</caption>
                    <thead>
                        <tr>
                            <th scope="col">Airplane ID</th>
                            <th scope="col">Airline</th>
                            <th scope="col">Model</th>
                            <th scope="col">Layout</th>
                            <th scope="col">Capacity</th>
                            <th scope="col">Status</th>
                            <th scope="col">Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="RptAirplanes" runat="server" OnItemCommand="RptAirplanes_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <th scope="row"><%# Eval("AirplaneId") %></th>
                                    <td><%# Eval("AirlineName") %></td>
                                    <td><%# Eval("Model") %></td>
                                    <td><%# Eval("SeatRows") %> &times; <%# Eval("SeatsPerRow") %></td>
                                    <td><strong><%# Eval("SeatCapacity") %></strong> seats</td>
                                    <td>
                                        <span class='pill <%# (bool)Eval("IsActive") ? "pill-active" : "pill-inactive" %>'>
                                            <%# (bool)Eval("IsActive") ? "Active" : "Inactive" %>
                                        </span>
                                    </td>
                                    <td>
                                        <div class="button-row">
                                            <asp:Button runat="server" Text="Edit" CommandName="EditAirplane" CommandArgument='<%# Eval("AirplaneId") %>'
                                                CssClass="btn btn-secondary btn-sm" CausesValidation="false" />
                                            <asp:Button runat="server" Text="Delete" CommandName="DeleteAirplane" CommandArgument='<%# Eval("AirplaneId") %>'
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
