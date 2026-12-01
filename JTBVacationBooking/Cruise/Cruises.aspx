<%@ Page Title="Manage Cruise Ships" Language="C#" MasterPageFile="~/Cruise/Cruise.Master" AutoEventWireup="true" CodeBehind="Cruises.aspx.cs" Inherits="JTBVacationBooking.Cruise.CruisesPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-banner">
        <div>
            <p class="eyebrow">FLEET CONFIGURATION</p>
            <h1>Cruise Ships &amp; Home Ports</h1>
            <p>Register cruise ships, configure departure ports and destination regions, and manage active status in <code>dbo.Cruises</code>.</p>
        </div>
        <div class="button-row">
            <a class="btn btn-secondary" href="Rooms.aspx">Manage Rooms &amp; Types</a>
        </div>
    </section>

    <asp:Panel ID="StatusPanel" runat="server" Visible="false" role="status" aria-live="polite">
        <asp:Literal ID="LitStatus" runat="server" Mode="Encode" />
    </asp:Panel>

    <div class="split-grid">
        <section class="panel-card">
            <h2><asp:Literal ID="LitFormHeading" runat="server" Text="Register New Cruise Ship" /></h2>
            <p class="panel-subtitle">Inactive ships are automatically excluded from live availability searches and new bookings.</p>

            <asp:HiddenField ID="HfEditMode" runat="server" Value="new" />

            <fieldset class="form-fieldset">
                <legend>Vessel Identity &amp; Route</legend>

                <div class="field-group">
                    <label for="<%= TxtCruiseId.ClientID %>">Cruise ID *</label>
                    <asp:TextBox ID="TxtCruiseId" runat="server" CssClass="input-control" MaxLength="20"
                        autocorrect="off" autocapitalize="none" spellcheck="false" />
                    <span class="field-hint">2&ndash;20 characters (e.g. <code>CRU-RM-04</code>).</span>
                </div>

                <div class="field-group">
                    <label for="<%= TxtCruiseName.ClientID %>">Cruise Ship Name *</label>
                    <asp:TextBox ID="TxtCruiseName" runat="server" CssClass="input-control" MaxLength="100" />
                    <span class="field-hint">Unique ship name returned in availability results.</span>
                </div>

                <div class="field-group">
                    <label for="<%= TxtCruiseLine.ClientID %>">Cruise Line *</label>
                    <asp:TextBox ID="TxtCruiseLine" runat="server" CssClass="input-control" MaxLength="100" />
                </div>

                <div class="form-row-grid">
                    <div class="field-group">
                        <label for="<%= TxtDeparturePort.ClientID %>">Departure Port *</label>
                        <asp:TextBox ID="TxtDeparturePort" runat="server" CssClass="input-control" MaxLength="100" />
                    </div>
                    <div class="field-group">
                        <label for="<%= TxtDestinationRegion.ClientID %>">Destination Region *</label>
                        <asp:TextBox ID="TxtDestinationRegion" runat="server" CssClass="input-control" MaxLength="100" />
                    </div>
                </div>

                <label class="checkbox-inline" for="<%= ChkIsActive.ClientID %>">
                    <asp:CheckBox ID="ChkIsActive" runat="server" Checked="true" />
                    <span>Active for cabin availability &amp; bookings</span>
                </label>
            </fieldset>

            <div class="button-row">
                <asp:Button ID="BtnSaveCruise" runat="server" Text="Save Cruise Ship" CssClass="btn btn-primary" OnClick="BtnSaveCruise_Click" CausesValidation="false" />
                <asp:Button ID="BtnResetForm" runat="server" Text="Clear / New" CssClass="btn btn-secondary" OnClick="BtnResetForm_Click" CausesValidation="false" />
            </div>
        </section>

        <section class="panel-card">
            <h2>Registered Cruise Fleet</h2>
            <p class="panel-subtitle">Select Edit to update ship details or active state. Ships without cabins can be deleted.</p>

            <div tabindex="0" role="region" aria-labelledby="cruises-table-caption" class="table-wrapper">
                <table class="data-table" style="--label-2: 'Ship &amp; Line'; --label-3: 'Port &amp; Region'; --label-4: 'Cabins'; --label-5: 'Bookings'; --label-6: 'Status'; --label-7: 'Actions';">
                    <caption id="cruises-table-caption">Cruise Ship Directory (<asp:Literal ID="LitCruiseCount" runat="server" Text="0" />)</caption>
                    <thead>
                        <tr>
                            <th scope="col">Cruise ID</th>
                            <th scope="col">Ship &amp; Line</th>
                            <th scope="col">Port &amp; Region</th>
                            <th scope="col">Cabins</th>
                            <th scope="col">Bookings</th>
                            <th scope="col">Status</th>
                            <th scope="col">Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="RptCruises" runat="server" OnItemCommand="RptCruises_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <th scope="row"><%#: Eval("CruiseId") %></th>
                                    <td>
                                        <strong><%#: Eval("CruiseName") %></strong><br />
                                        <span class="field-hint"><%#: Eval("CruiseLine") %></span>
                                    </td>
                                    <td>
                                        <%#: Eval("DeparturePort") %><br />
                                        <span class="field-hint">&rarr; <%#: Eval("DestinationRegion") %></span>
                                    </td>
                                    <td><strong><%# Eval("ActiveCabins") %></strong> / <%# Eval("TotalCabins") %></td>
                                    <td><%# Eval("ConfirmedBookings") %></td>
                                    <td>
                                        <span class='pill <%# (bool)Eval("IsActive") ? "pill-active" : "pill-inactive" %>'>
                                            <%# (bool)Eval("IsActive") ? "Active" : "Inactive" %>
                                        </span>
                                    </td>
                                    <td>
                                        <div class="button-row">
                                            <asp:Button runat="server" Text="Edit" CommandName="EditCruise" CommandArgument='<%# Eval("CruiseId") %>'
                                                CssClass="btn btn-secondary btn-sm" CausesValidation="false" />
                                            <asp:Button runat="server" Text="Delete" CommandName="DeleteCruise" CommandArgument='<%# Eval("CruiseId") %>'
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
