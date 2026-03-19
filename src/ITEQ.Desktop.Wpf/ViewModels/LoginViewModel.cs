using ITEQ.Desktop.Wpf.Commands;
#nullable enable
using System;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Input;
using ITEQ.Client.Common;


namespace ITEQ.Desktop.Wpf.ViewModels;

public sealed class LoginViewModel : INotifyPropertyChanged
{
    private readonly ApiClient _api;
    private readonly string _startModule;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? RequestClose;
    public event EventHandler<LoginSucceededEventArgs>? LoginSucceeded;

    private string _username = "";
    private string _password = "";
    private string _errorMessage = "";

    public string Username
    {
        get => _username;
        set { _username = value; OnChanged(); }
    }

    public string Password
    {
        get => _password;
        set { _password = value; OnChanged(); }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set { _errorMessage = value; OnChanged(); }
    }

    public ICommand LoginCommand { get; }
    public ICommand TestConnectionCommand { get; }

    public LoginViewModel(ApiClient api, string startModule)
    {
        _api = api;
        _startModule = startModule;

        // Load token if exists
        var token = AuthTokenStore.LoadToken();
        if (!string.IsNullOrWhiteSpace(token))
            _api.SetToken(token);

        LoginCommand = new RelayCommand(async (obj) => await LoginAsync(), (obj) => CanLogin());
        TestConnectionCommand = new RelayCommand(async (obj) => await TestConnectionAsync(), (obj) => true);
    }

    private bool CanLogin() =>
        !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);

    private async Task TestConnectionAsync()
    {
        ErrorMessage = "";
        try
        {
            // Try lightweight health endpoints (one of them should exist)
            var endpoints = new[] { "/health", "/api/health", "/healthz" };
            foreach (var ep in endpoints)
            {
                var res = await _api.GetAsync(ep);
                if (res.IsSuccessStatusCode)
                {
                    ErrorMessage = "Connection OK.";
                    return;
                }
            }

            ErrorMessage = "Server reachable but health endpoint not found. (Still OK if API has no health route.)";
        }
        catch
        {
            ErrorMessage = "Cannot reach server. Check C:\\ProgramData\\ITEQ\\client.json (baseUrl).";
        }
    }

    private async Task LoginAsync()
    {
        ErrorMessage = "";

        try
        {
            // Try common login endpoints; adjust later once you confirm exact POS login route
            var endpoints = new[]
            {
                "/auth/login",
                "/api/auth/login",
                "/pos/auth/login",
                "/api/pos/auth/login"
            };

            foreach (var ep in endpoints)
            {
                var res = await _api.PostAsync(ep, new { username = Username, password = Password });
                if (!res.IsSuccessStatusCode) continue;

                var body = await res.Content.ReadAsStringAsync();

                // Accept token response formats: {token}, {accessToken}, {jwt}
                string? token = null;
                using (var doc = JsonDocument.Parse(body))
                {
                    var root = doc.RootElement;
                    if (root.ValueKind == JsonValueKind.Object)
                    {
                        if (root.TryGetProperty("token", out var t) && t.ValueKind == JsonValueKind.String) token = t.GetString();
                        else if (root.TryGetProperty("accessToken", out var a) && a.ValueKind == JsonValueKind.String) token = a.GetString();
                        else if (root.TryGetProperty("jwt", out var j) && j.ValueKind == JsonValueKind.String) token = j.GetString();
                    }
                }

                if (string.IsNullOrWhiteSpace(token))
                {
                    ErrorMessage = "Login succeeded but token was not returned by API.";
                    return;
                }

                AuthTokenStore.SaveToken(token);
                _api.SetToken(token);

                LoginSucceeded?.Invoke(this, new LoginSucceededEventArgs(_startModule, Username));
                RequestClose?.Invoke(this, EventArgs.Empty);
                return;
            }

            ErrorMessage = "Login failed. Check username/password or confirm the correct login endpoint.";
        }
        catch (Exception ex)
        {
            ErrorMessage = "Login error: " + ex.Message;
        }
    }

    private void OnChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        // Ensure ApiClient and DTOs are referenced
        if (LoginCommand is RelayCommand rc) rc.RaiseCanExecuteChanged();
    }
}

public sealed class LoginSucceededEventArgs : EventArgs
{
    public string StartModule { get; }
    public string Username { get; }
    public LoginSucceededEventArgs(string startModule, string username = "")
    {
        StartModule = startModule;
        Username = username;
    }
}