using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace MauiMigrationDemo.Services;

public interface IApiClient
{
    Task<bool> LoginAsync(string email, string password);
    Task<List<Item>> GetItemsAsync();
    Task<Item?> GetItemAsync(int id);
}

/// <summary>
/// Production-grade HTTP client demonstrating patterns from real banking integrations:
/// - JWT bearer token authentication
/// - Exponential backoff retry for transient failures
/// - Timeout protection
/// - Structured error handling
/// 
/// XAMARIN MIGRATION NOTE: HttpClient usage is identical between Xamarin and MAUI.
/// What changes: in MAUI you should register HttpClient via DI in MauiProgram.cs
/// for proper lifecycle management (avoids socket exhaustion).
/// </summary>
public class ApiClient : IApiClient
{
    private const string BaseUrl = "https://api.example.com/v1";
    private const int MaxRetries = 3;

    private readonly HttpClient _http;
    private string? _authToken;

    public ApiClient()
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(BaseUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public async Task<bool> LoginAsync(string email, string password)
    {
        var payload = new { email, password };

        try
        {
            var response = await CallWithRetryAsync(() =>
                _http.PostAsJsonAsync("/auth/login", payload));

            if (!response.IsSuccessStatusCode)
                return false;

            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (result?.Token is null)
                return false;

            _authToken = result.Token;
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _authToken);

            // In production: store securely via SecureStorage
            await SecureStorage.Default.SetAsync("auth_token", result.Token);

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Login failed: {ex.Message}");
            return false;
        }
    }

    public async Task<List<Item>> GetItemsAsync()
    {
        try
        {
            var response = await CallWithRetryAsync(() => _http.GetAsync("/items"));
            response.EnsureSuccessStatusCode();
            var items = await response.Content.ReadFromJsonAsync<List<Item>>();
            return items ?? new List<Item>();
        }
        catch
        {
            return new List<Item>();
        }
    }

    public async Task<Item?> GetItemAsync(int id)
    {
        try
        {
            var response = await CallWithRetryAsync(() => _http.GetAsync($"/items/{id}"));

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<Item>();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Generic retry with exponential backoff for transient HTTP failures.
    /// Pattern used in production banking APIs to handle network blips
    /// without losing transactions.
    /// </summary>
    private async Task<HttpResponseMessage> CallWithRetryAsync(
        Func<Task<HttpResponseMessage>> apiCall)
    {
        var attempt = 0;

        while (true)
        {
            try
            {
                var response = await apiCall();

                // Retry on transient server errors
                if ((int)response.StatusCode >= 500 && attempt < MaxRetries)
                {
                    attempt++;
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                    await Task.Delay(delay);
                    continue;
                }

                return response;
            }
            catch (HttpRequestException) when (attempt < MaxRetries)
            {
                attempt++;
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                await Task.Delay(delay);
            }
            catch (TaskCanceledException) when (attempt < MaxRetries)
            {
                attempt++;
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
    }
}

public record LoginResponse(string Token, string RefreshToken);

public record Item(int Id, string Name, string Description, decimal Price);
