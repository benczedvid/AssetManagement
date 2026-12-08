using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssetManagement.Application.Common.Interfaces.Mdm;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Mdm.Intune;

/// <summary>
/// Microsoft Intune, called through Microsoft Graph.
/// </summary>
/// <remarks>
/// Ring support, as documented by Microsoft for the "Play lost device sound" remote action:
/// <list type="bullet">
/// <item>Android Enterprise corporate-owned devices (dedicated, fully managed, corporate-owned work profile).</item>
/// <item>iOS/iPadOS: supervised devices in lost mode only. Lost mode locks the device, so it is never turned on from here.</item>
/// <item>Windows and macOS: not supported.</item>
/// </list>
/// </remarks>
public sealed class IntuneMdmProvider : IMdmProvider
{
    private const string SelectedProperties =
        "id,deviceName,serialNumber,imei,operatingSystem,osVersion,managedDeviceOwnerType,isSupervised,lostModeState,lastSyncDateTime";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly IIntuneAccessTokenProvider _accessTokenProvider;
    private readonly IntuneOptions _options;
    private readonly ILogger<IntuneMdmProvider> _logger;
    private readonly string _baseUrl;

    public IntuneMdmProvider(
        HttpClient httpClient,
        IIntuneAccessTokenProvider accessTokenProvider,
        IOptions<IntuneOptions> options,
        ILogger<IntuneMdmProvider> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(accessTokenProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _httpClient = httpClient;
        _accessTokenProvider = accessTokenProvider;
        _options = options.Value;
        _logger = logger;
        _baseUrl = _options.GraphBaseUrl.TrimEnd('/');
    }

    public string Name => "Intune";

    public bool IsEnabled => true;

    public async Task<MdmDevice?> GetDeviceAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);

        var url = $"{_baseUrl}/deviceManagement/managedDevices/{Uri.EscapeDataString(deviceId)}?$select={SelectedProperties}";

        using var response = await SendAsync(HttpMethod.Get, url, content: null, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);

        var device = await response.Content.ReadFromJsonAsync<ManagedDevice>(SerializerOptions, cancellationToken);

        return device?.Id is null ? null : Map(device);
    }

    public async Task<MdmDevice?> FindDeviceAsync(MdmDeviceLookup lookup, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lookup);

        var device = await FindByAsync("serialNumber", lookup.SerialNumber, cancellationToken);

        if (device is null && !string.IsNullOrWhiteSpace(lookup.Imei))
        {
            device = await FindByAsync("imei", lookup.Imei, cancellationToken);
        }

        return device;
    }

    public async Task<IReadOnlyList<MdmDevice>> GetAllDevicesAsync(CancellationToken cancellationToken = default)
    {
        var devices = new List<MdmDevice>();
        string? url = $"{_baseUrl}/deviceManagement/managedDevices?$select={SelectedProperties}";

        while (url is not null)
        {
            using var response = await SendAsync(HttpMethod.Get, url, content: null, cancellationToken);

            await EnsureSuccessAsync(response, cancellationToken);

            var page = await response.Content.ReadFromJsonAsync<ManagedDevicePage>(SerializerOptions, cancellationToken);

            devices.AddRange(page?.Value?.Where(device => device.Id is not null).Select(Map) ?? []);
            url = page?.NextLink;
        }

        return devices;
    }

    public async Task RingDeviceAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);

        var url = $"{_baseUrl}/deviceManagement/managedDevices/{Uri.EscapeDataString(deviceId)}/playLostModeSound";

        // Graph types durationInMinutes as a string.
        var body = JsonContent.Create(
            new { durationInMinutes = _options.RingDurationMinutes.ToString(CultureInfo.InvariantCulture) },
            options: SerializerOptions);

        using var response = await SendAsync(HttpMethod.Post, url, body, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new MdmDeviceNotFoundException(deviceId);
        }

        await EnsureSuccessAsync(response, cancellationToken);
    }

    /// <summary>
    /// Decides whether Intune can ring the device.
    /// </summary>
    public static MdmRingAvailability GetRingAvailability(
        string? operatingSystem,
        string? ownerType,
        bool? isSupervised,
        string? lostModeState)
    {
        var os = operatingSystem?.Trim() ?? string.Empty;
        var isCorporate = string.Equals(ownerType, "company", StringComparison.OrdinalIgnoreCase);

        if (os.StartsWith("Android", StringComparison.OrdinalIgnoreCase))
        {
            return isCorporate ? MdmRingAvailability.Available : MdmRingAvailability.NotCorporateOwned;
        }

        if (os.Equals("iOS", StringComparison.OrdinalIgnoreCase) || os.Equals("iPadOS", StringComparison.OrdinalIgnoreCase))
        {
            if (isSupervised != true)
            {
                return MdmRingAvailability.NotSupervised;
            }

            return string.Equals(lostModeState, "enabled", StringComparison.OrdinalIgnoreCase)
                ? MdmRingAvailability.Available
                : MdmRingAvailability.LostModeRequired;
        }

        return MdmRingAvailability.UnsupportedPlatform;
    }

    private async Task<MdmDevice?> FindByAsync(string property, string value, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        // OData string literals escape a single quote by doubling it.
        var literal = value.Trim().Replace("'", "''", StringComparison.Ordinal);
        var filter = Uri.EscapeDataString($"{property} eq '{literal}'");
        var url = $"{_baseUrl}/deviceManagement/managedDevices?$filter={filter}&$select={SelectedProperties}";

        using var response = await SendAsync(HttpMethod.Get, url, content: null, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        var page = await response.Content.ReadFromJsonAsync<ManagedDevicePage>(SerializerOptions, cancellationToken);
        var devices = page?.Value?.Where(device => device.Id is not null).ToList() ?? [];

        if (devices.Count > 1)
        {
            // Re-enrolling a device leaves the old record behind; the last synchronized one is the live one.
            _logger.LogInformation(
                "Intune has {Count} devices with {Property} '{Value}'; using the last synchronized one.",
                devices.Count,
                property,
                value);
        }

        var match = devices
            .OrderByDescending(device => device.LastSyncDateTime ?? DateTimeOffset.MinValue)
            .FirstOrDefault();

        return match is null ? null : Map(match);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        var accessToken = await _accessTokenProvider.GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            return await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new MdmProviderException("Microsoft Graph could not be reached.", null, exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MdmProviderException("The Microsoft Graph request timed out.", null, exception);
        }
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        _logger.LogWarning(
            "Intune request {Method} {Path} failed with {StatusCode}: {Body}",
            response.RequestMessage?.Method,
            response.RequestMessage?.RequestUri?.AbsolutePath,
            (int)response.StatusCode,
            body);

        throw new MdmProviderException(
            $"Microsoft Graph returned {(int)response.StatusCode} for the Intune request.",
            (int)response.StatusCode);
    }

    private static MdmDevice Map(ManagedDevice device) =>
        new(
            device.Id!,
            device.DeviceName,
            device.SerialNumber,
            device.OperatingSystem,
            GetRingAvailability(device.OperatingSystem, device.ManagedDeviceOwnerType, device.IsSupervised, device.LostModeState),
            device.OsVersion,
            device.Imei,
            device.LastSyncDateTime);

    private sealed record ManagedDevicePage(
        [property: JsonPropertyName("value")] IReadOnlyList<ManagedDevice>? Value,
        [property: JsonPropertyName("@odata.nextLink")] string? NextLink);

    private sealed record ManagedDevice(
        string? Id,
        string? DeviceName,
        string? SerialNumber,
        string? Imei,
        string? OperatingSystem,
        string? OsVersion,
        string? ManagedDeviceOwnerType,
        bool? IsSupervised,
        string? LostModeState,
        DateTimeOffset? LastSyncDateTime);
}
