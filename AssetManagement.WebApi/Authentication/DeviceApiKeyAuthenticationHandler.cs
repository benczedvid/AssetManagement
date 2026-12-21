using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace AssetManagement.WebApi.Authentication;

/// <summary>
/// The API keys of the device agent app (<c>DeviceAgent:ApiKeys</c>).
/// </summary>
/// <remarks>
/// The keys are secrets: keep them in user secrets or the server's secret store, not in appsettings.json.
/// More than one key can be valid at a time, so a key can be rotated without a gap.
/// </remarks>
public sealed class DeviceApiKeyOptions
{
    public const string SectionName = "DeviceAgent";

    public string[] ApiKeys { get; init; } = [];
}

/// <summary>
/// Authenticates the device agent app by the API key in the <c>X-Device-Api-Key</c> header.
/// </summary>
/// <remarks>
/// It is used only by the device endpoints, never by the user endpoints, which keep the Entra ID bearer token.
/// The keys are compared in constant time. Without a configured key every request is rejected.
/// </remarks>
public sealed class DeviceApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string AuthenticationScheme = "DeviceApiKey";
    public const string HeaderName = "X-Device-Api-Key";
    public const string DeviceAgentRole = "DeviceAgent";

    private readonly IOptionsMonitor<DeviceApiKeyOptions> _apiKeyOptions;

    public DeviceApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        IOptionsMonitor<DeviceApiKeyOptions> apiKeyOptions,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
        _apiKeyOptions = apiKeyOptions;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var values) || string.IsNullOrWhiteSpace(values.ToString()))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!IsValidKey(values.ToString()))
        {
            return Task.FromResult(AuthenticateResult.Fail("The device API key is invalid."));
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, "Device agent"),
                new Claim(ClaimTypes.Role, DeviceAgentRole)
            ],
            AuthenticationScheme);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), AuthenticationScheme);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private bool IsValidKey(string presentedKey)
    {
        var presentedHash = SHA256.HashData(Encoding.UTF8.GetBytes(presentedKey.Trim()));
        var isValid = false;

        foreach (var configuredKey in _apiKeyOptions.CurrentValue.ApiKeys ?? [])
        {
            if (string.IsNullOrWhiteSpace(configuredKey))
            {
                continue;
            }

            var configuredHash = SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey.Trim()));

            // Every key is compared, so the time does not tell which one matched.
            isValid |= CryptographicOperations.FixedTimeEquals(presentedHash, configuredHash);
        }

        return isValid;
    }
}
