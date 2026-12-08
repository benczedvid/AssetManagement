using System.Net;
using System.Text;
using AssetManagement.Application.Common.Interfaces.Mdm;
using AssetManagement.Infrastructure.Mdm.Intune;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AssetManagement.Tests.Infrastructure.Mdm;

[TestClass]
public sealed class IntuneMdmProviderTests
{
    private const string BaseUrl = "https://graph.test/beta";

    [TestMethod]
    public async Task FindDeviceAsync_Should_Filter_By_Serial_Number_And_Pick_The_Last_Synchronized_Device()
    {
        var handler = new IntuneTestHttpHandler()
            .Respond(HttpMethod.Get, "serialNumber eq 'SN''1'", HttpStatusCode.OK, """
                {
                  "value": [
                    { "id": "old", "deviceName": "PDT régi", "serialNumber": "SN'1", "operatingSystem": "Android",
                      "managedDeviceOwnerType": "company", "lastSyncDateTime": "2026-01-01T00:00:00Z" },
                    { "id": "new", "deviceName": "PDT új", "serialNumber": "SN'1", "operatingSystem": "Android",
                      "managedDeviceOwnerType": "company", "lastSyncDateTime": "2026-12-01T00:00:00Z" }
                  ]
                }
                """);

        var device = await CreateProvider(handler).FindDeviceAsync(new MdmDeviceLookup("SN'1", null));

        Assert.IsNotNull(device);
        Assert.AreEqual("new", device.DeviceId);
        Assert.AreEqual("PDT új", device.DeviceName);
        Assert.AreEqual(MdmRingAvailability.Available, device.RingAvailability);

        var request = handler.Requests.Single();
        Assert.AreEqual("Bearer", request.Authorization?.Scheme);
        Assert.AreEqual("test-token", request.Authorization?.Parameter);
        StringAssert.StartsWith(request.Url, $"{BaseUrl}/deviceManagement/managedDevices?$filter=");
    }

    [TestMethod]
    public async Task FindDeviceAsync_Should_Fall_Back_To_Imei()
    {
        var handler = new IntuneTestHttpHandler()
            .Respond(HttpMethod.Get, "serialNumber eq", HttpStatusCode.OK, """{ "value": [] }""")
            .Respond(HttpMethod.Get, "imei eq '356938035643809'", HttpStatusCode.OK, """
                { "value": [ { "id": "d1", "operatingSystem": "iOS", "isSupervised": true, "lostModeState": "disabled" } ] }
                """);

        var device = await CreateProvider(handler).FindDeviceAsync(new MdmDeviceLookup("SN-1", "356938035643809"));

        Assert.IsNotNull(device);
        Assert.AreEqual("d1", device.DeviceId);
        Assert.AreEqual(MdmRingAvailability.LostModeRequired, device.RingAvailability);
        Assert.HasCount(2, handler.Requests);
    }

    [TestMethod]
    public async Task FindDeviceAsync_Should_Return_Null_When_Nothing_Matches()
    {
        var handler = new IntuneTestHttpHandler()
            .Respond(HttpMethod.Get, "serialNumber eq", HttpStatusCode.OK, """{ "value": [] }""");

        var device = await CreateProvider(handler).FindDeviceAsync(new MdmDeviceLookup("SN-1", null));

        Assert.IsNull(device);
        Assert.HasCount(1, handler.Requests);
    }

    [TestMethod]
    public async Task GetAllDevicesAsync_Should_Follow_The_Next_Links()
    {
        var handler = new IntuneTestHttpHandler()
            .Respond(HttpMethod.Get, "skiptoken=2", HttpStatusCode.OK, """
                { "value": [ { "id": "d2", "serialNumber": "SN2", "operatingSystem": "Windows", "osVersion": "10.0.26100.1" } ] }
                """)
            .Respond(HttpMethod.Get, "/deviceManagement/managedDevices?$select=", HttpStatusCode.OK, """
                {
                  "@odata.nextLink": "https://graph.test/beta/deviceManagement/managedDevices?$skiptoken=2",
                  "value": [ { "id": "d1", "serialNumber": "SN1", "imei": "35693803564380", "operatingSystem": "Android",
                               "osVersion": "13", "managedDeviceOwnerType": "company", "lastSyncDateTime": "2026-12-07T10:00:00Z" } ]
                }
                """);

        var devices = await CreateProvider(handler).GetAllDevicesAsync();

        Assert.HasCount(2, devices);
        var first = devices[0];
        Assert.AreEqual("d1", first.DeviceId);
        Assert.AreEqual("13", first.OperatingSystemVersion);
        Assert.AreEqual("35693803564380", first.Imei);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero), first.LastSyncAtUtc);
        Assert.AreEqual("10.0.26100.1", devices[1].OperatingSystemVersion);
        Assert.AreEqual(MdmRingAvailability.UnsupportedPlatform, devices[1].RingAvailability);
        Assert.HasCount(2, handler.Requests);
    }

    [TestMethod]
    public async Task GetDeviceAsync_Should_Return_Null_When_Intune_Returns_NotFound()
    {
        var handler = new IntuneTestHttpHandler();

        var device = await CreateProvider(handler).GetDeviceAsync("gone");

        Assert.IsNull(device);
        StringAssert.StartsWith(handler.Requests.Single().Url, $"{BaseUrl}/deviceManagement/managedDevices/gone?$select=");
    }

    [TestMethod]
    public async Task GetDeviceAsync_Should_Throw_With_Status_When_Intune_Refuses()
    {
        var handler = new IntuneTestHttpHandler()
            .Respond(HttpMethod.Get, "/managedDevices/d1", HttpStatusCode.Forbidden, """{ "error": { "code": "Forbidden" } }""");

        var exception = await Assert.ThrowsExactlyAsync<MdmProviderException>(() => CreateProvider(handler).GetDeviceAsync("d1"));

        Assert.AreEqual(403, exception.StatusCode);
    }

    [TestMethod]
    public async Task RingDeviceAsync_Should_Post_PlayLostModeSound_With_The_Duration()
    {
        var handler = new IntuneTestHttpHandler()
            .Respond(HttpMethod.Post, "/managedDevices/d1/playLostModeSound", HttpStatusCode.NoContent, string.Empty);

        await CreateProvider(handler, ringDurationMinutes: 5).RingDeviceAsync("d1");

        var request = handler.Requests.Single();
        Assert.AreEqual(HttpMethod.Post, request.Method);
        Assert.AreEqual($"{BaseUrl}/deviceManagement/managedDevices/d1/playLostModeSound", request.Url);
        Assert.AreEqual("""{"durationInMinutes":"5"}""", request.Body);
    }

    [TestMethod]
    public async Task RingDeviceAsync_Should_Throw_DeviceNotFound_When_Intune_Returns_NotFound()
    {
        var handler = new IntuneTestHttpHandler();

        var exception = await Assert.ThrowsExactlyAsync<MdmDeviceNotFoundException>(() => CreateProvider(handler).RingDeviceAsync("d1"));

        Assert.AreEqual("d1", exception.DeviceId);
    }

    [TestMethod]
    public async Task RingDeviceAsync_Should_Wrap_Network_Errors()
    {
        var handler = new IntuneTestHttpHandler { ThrowOnSend = new HttpRequestException("offline") };

        var exception = await Assert.ThrowsExactlyAsync<MdmProviderException>(() => CreateProvider(handler).RingDeviceAsync("d1"));

        Assert.IsNull(exception.StatusCode);
    }

    [TestMethod]
    [DataRow("Android", "company", null, null, MdmRingAvailability.Available)]
    [DataRow("AndroidEnterprise", "company", null, null, MdmRingAvailability.Available)]
    [DataRow("Android", "personal", null, null, MdmRingAvailability.NotCorporateOwned)]
    [DataRow("iOS", "company", true, "enabled", MdmRingAvailability.Available)]
    [DataRow("iPadOS", "company", true, "disabled", MdmRingAvailability.LostModeRequired)]
    [DataRow("iOS", "company", false, "enabled", MdmRingAvailability.NotSupervised)]
    [DataRow("Windows", "company", null, null, MdmRingAvailability.UnsupportedPlatform)]
    [DataRow("macOS", "company", true, null, MdmRingAvailability.UnsupportedPlatform)]
    [DataRow(null, null, null, null, MdmRingAvailability.UnsupportedPlatform)]
    public void GetRingAvailability_Should_Follow_The_Intune_Platform_Rules(
        string? operatingSystem,
        string? ownerType,
        bool? isSupervised,
        string? lostModeState,
        MdmRingAvailability expected)
    {
        var actual = IntuneMdmProvider.GetRingAvailability(operatingSystem, ownerType, isSupervised, lostModeState);

        Assert.AreEqual(expected, actual);
    }

    private static IntuneMdmProvider CreateProvider(IntuneTestHttpHandler handler, int ringDurationMinutes = 2) =>
        new(
            new HttpClient(handler),
            new FakeTokenProvider(),
            Options.Create(new IntuneOptions { GraphBaseUrl = BaseUrl + "/", RingDurationMinutes = ringDurationMinutes }),
            NullLogger<IntuneMdmProvider>.Instance);

    private sealed class FakeTokenProvider : IIntuneAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult("test-token");
    }

    private sealed record RecordedRequest(
        HttpMethod Method,
        string Url,
        System.Net.Http.Headers.AuthenticationHeaderValue? Authorization,
        string? Body);

    /// <summary>
    /// Answers with the first canned response whose method matches and whose fragment is in the decoded URL;
    /// anything else gets 404.
    /// </summary>
    private sealed class IntuneTestHttpHandler : HttpMessageHandler
    {
        private readonly List<(HttpMethod Method, string Fragment, HttpStatusCode Status, string Body)> _responses = [];

        public List<RecordedRequest> Requests { get; } = [];

        public Exception? ThrowOnSend { get; init; }

        public IntuneTestHttpHandler Respond(HttpMethod method, string urlFragment, HttpStatusCode status, string body)
        {
            _responses.Add((method, urlFragment, status, body));
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (ThrowOnSend is not null)
            {
                throw ThrowOnSend;
            }

            var url = Uri.UnescapeDataString(request.RequestUri!.AbsoluteUri);
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new RecordedRequest(request.Method, url, request.Headers.Authorization, body));

            var match = _responses.FirstOrDefault(response =>
                response.Method == request.Method && url.Contains(response.Fragment, StringComparison.Ordinal));

            if (match.Fragment is null)
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("""{ "error": { "code": "ResourceNotFound" } }""", Encoding.UTF8, "application/json")
                };
            }

            return new HttpResponseMessage(match.Status)
            {
                Content = new StringContent(match.Body, Encoding.UTF8, "application/json")
            };
        }
    }
}
