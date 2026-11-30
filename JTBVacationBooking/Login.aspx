<%@ Page Title="Log in" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="JTBVacationBooking.Login" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="auth-layout">
        <div class="auth-intro">
            <p class="eyebrow">WELCOME BACK</p>
            <h1>Your next adventure is waiting.</h1>
            <p>Log in to search live flights, explore Caribbean cruises, and reserve your getaway.</p>
            <div class="demo-hint-box">
                <strong>Quick LocalDB Demo Account</strong>
                <span>Email: <code>demo@jtbvacation.com</code> &middot; Password: <code>Demo@1234</code></span>
            </div>
        </div>
        <div class="auth-card">
            <h2>Sign in</h2>
            <p class="muted">Enter your account credentials below.</p>
            <asp:Panel ID="RegisteredBanner" runat="server" Visible="false" CssClass="success-summary" role="status" aria-live="polite">
                Account created! Sign in with your email and password below.
            </asp:Panel>
            <asp:ValidationSummary ID="LoginSummary" runat="server" CssClass="validation-summary" />
            <div class="field">
                <label for="<%= Email.ClientID %>">Email address *</label>
                <asp:TextBox ID="Email" runat="server" CssClass="form-control" TextMode="Email" MaxLength="254"
                    autocomplete="username" spellcheck="false" required="required" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="Email" ErrorMessage="Email is required." CssClass="field-error" Display="Dynamic" />
            </div>
            <div class="field">
                <label for="<%= Password.ClientID %>">Password *</label>
                <asp:TextBox ID="Password" runat="server" CssClass="form-control" TextMode="Password"
                    autocomplete="current-password" required="required" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="Password" ErrorMessage="Password is required." CssClass="field-error" Display="Dynamic" />
            </div>
            <asp:Label ID="LoginMessage" runat="server" CssClass="message-error" EnableViewState="false" role="status" aria-live="polite" />
            <asp:Button ID="LoginButton" runat="server" Text="Sign in to your account" CssClass="primary-button full-button" OnClick="LoginButton_Click" />
            <p class="auth-switch">New to JTB Vacation Booking? <a href="Register.aspx">Create an account</a></p>
        </div>
    </section>
</asp:Content>
