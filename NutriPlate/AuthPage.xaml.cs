using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace NutriPlate;

[QueryProperty(nameof(Mode), "mode")]
public partial class AuthPage : ContentPage
{
    private readonly Supabase.Client supabase;
    private readonly ILogger<AuthPage> logger;
    private bool isRegister;
    private bool isSubmitting;

    public AuthPage(Supabase.Client supabase, ILogger<AuthPage> logger)
    {
        InitializeComponent();
        this.supabase = supabase;
        this.logger = logger;
    }

    public string Mode
    {
        set => SetMode(value == "register");
    }

    private void SetMode(bool register)
    {
        isRegister = register;
        Heading.Text = register ? "Create your account" : "Welcome back";
        Description.Text = register ? "Start your journey with NutriPlate." : "Log in to continue your journey.";
        SubmitButton.Text = register ? "Create account" : "Log in";
        SwitchButton.Text = register ? "Already have an account? Log in" : "New here? Create an account";
        PasswordEntry.Text = string.Empty;
        ErrorLabel.IsVisible = false;
    }

    private void OnSwitchClicked(object sender, EventArgs e) => SetMode(!isRegister);

    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        if (isSubmitting) return;

        var email = EmailEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(email) || !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email)
        {
            ErrorLabel.Text = "Enter a valid email address.";
            ErrorLabel.IsVisible = true;
            return;
        }

        var password = PasswordEntry.Text;
        if (string.IsNullOrWhiteSpace(password))
        {
            ErrorLabel.Text = "Enter your password.";
            ErrorLabel.IsVisible = true;
            return;
        }

        ErrorLabel.IsVisible = false;
        isSubmitting = true;
        SubmitButton.IsEnabled = false;
        SwitchButton.IsEnabled = false;
        try
        {
            var session = isRegister
                ? (await supabase.Auth.SignUpAsync(Supabase.Gotrue.Constants.SignUpType.Email, email, password)).Session
                : await supabase.Auth.SignIn(email, password);

            PasswordEntry.Text = string.Empty;
            if (isRegister && string.IsNullOrEmpty(session?.AccessToken))
            {
                await DisplayAlertAsync("Registration incomplete", "The server did not create a login session. Email confirmation may still be enabled in the Supabase project settings.", "OK");
                SetMode(false);
                return;
            }

            if (string.IsNullOrEmpty(session?.AccessToken))
                throw new InvalidOperationException("No authentication session was returned.");

            await Shell.Current.GoToAsync("//NutritionalProfile");
        }
        catch (Supabase.Gotrue.Exceptions.GotrueException exception)
        {
            logger.LogWarning(exception, "Supabase authentication failed.");
            ErrorLabel.Text = $"Account service: {exception.Message}";
            ErrorLabel.IsVisible = true;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Supabase authentication failed.");
            ErrorLabel.Text = isRegister
                ? "Unable to create your account. Check your details and connection, then try again."
                : "Unable to log in. Check your email, password and connection, then try again.";
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            isSubmitting = false;
            SubmitButton.IsEnabled = true;
            SwitchButton.IsEnabled = true;
        }
    }
}
