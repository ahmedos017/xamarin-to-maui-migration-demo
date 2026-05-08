using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiMigrationDemo.Services;

namespace MauiMigrationDemo.ViewModels;

/// <summary>
/// Login screen ViewModel using CommunityToolkit.Mvvm source generators.
/// 
/// XAMARIN MIGRATION NOTE:
/// In Xamarin you'd typically write:
///   - Manual INotifyPropertyChanged implementation (50+ lines of boilerplate)
///   - ICommand backed by Command class with manual CanExecute logic
/// 
/// MAUI + CommunityToolkit.Mvvm replaces all of that with [ObservableProperty] 
/// and [RelayCommand] source generators - cleaner, less code, better performance.
/// </summary>
public partial class LoginViewModel : ObservableObject
{
    private readonly IApiClient _api;

    public LoginViewModel() : this(new ApiClient()) { }

    public LoginViewModel(IApiClient api)
    {
        _api = api;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool isBusy;

    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string errorMessage = string.Empty;

    public bool IsNotBusy => !IsBusy;
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (IsBusy) return;

        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Email and password are required";
            return;
        }

        IsBusy = true;

        try
        {
            var success = await _api.LoginAsync(Email, Password);

            if (!success)
            {
                ErrorMessage = "Invalid credentials";
                return;
            }

            // MAUI Shell navigation - replaces Xamarin's NavigationPage.PushAsync()
            await Shell.Current.GoToAsync("//items");
        }
        catch (Exception ex)
        {
            ErrorMessage = "Network error. Please try again.";
            // In production: log ex via ILogger
            System.Diagnostics.Debug.WriteLine($"Login error: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
