using System.Net;
using AssetManagement.Application.Common.Interfaces.Users;
using AssetManagement.Infrastructure.Identity.UserSynchronization;

namespace AssetManagement.Tests.Infrastructure.Identity
{
    [TestClass]
    public sealed class MicrosoftGraphEntraUserDirectoryTests
    {
        private static readonly Guid TenantId = Guid.NewGuid();
        private static readonly Guid UserA = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid UserB = Guid.Parse("22222222-2222-2222-2222-222222222222");
        private static readonly Guid UserC = Guid.Parse("33333333-3333-3333-3333-333333333333");

        [TestMethod]
        public async Task GetUserChangesAsync_Should_Read_Every_Page_Of_A_Full_Round()
        {
            var handler = new GraphTestHttpHandler()
                .Respond("/v1.0/users/delta()?$select=", $$"""
                    {
                      "@odata.nextLink": "https://graph.test/v1.0/users/delta()?$skiptoken=page2",
                      "value": [
                        { "id": "{{UserA}}", "displayName": "Alfa Anna", "givenName": "Anna", "surname": "Alfa",
                          "employeeId": "E1", "accountEnabled": true, "userType": "Member", "department": "IT" },
                        { "id": "{{UserB}}", "displayName": "Vendég Béla", "accountEnabled": true, "userType": "Guest" }
                      ]
                    }
                    """)
                .Respond("/v1.0/users/delta()?$skiptoken=page2", $$"""
                    {
                      "@odata.deltaLink": "https://graph.test/v1.0/users/delta()?$deltatoken=abc",
                      "value": [
                        { "id": "{{UserC}}", "@removed": { "reason": "changed" } }
                      ]
                    }
                    """);

            var directory = new MicrosoftGraphEntraUserDirectory(handler.CreateClient(), TenantId);

            var result = await directory.GetUserChangesAsync(null);

            Assert.IsTrue(result.IsFullSynchronization);
            Assert.AreEqual("https://graph.test/v1.0/users/delta()?$deltatoken=abc", result.DeltaLink);
            Assert.AreEqual(3, result.Changes.Count);

            var a = result.Changes.Single(change => change.EntraObjectId == UserA);
            Assert.IsTrue(a.IsMember);
            Assert.IsFalse(a.IsRemoved);
            Assert.AreEqual("Alfa Anna", a.Profile!.DisplayName);
            Assert.AreEqual("E1", a.Profile.EmployeeNumber);
            Assert.AreEqual("IT", a.Profile.Department);
            Assert.IsTrue(a.Profile.IsAccountEnabled);

            Assert.IsFalse(result.Changes.Single(change => change.EntraObjectId == UserB).IsMember);
            Assert.IsTrue(result.Changes.Single(change => change.EntraObjectId == UserC).IsRemoved);
        }

        [TestMethod]
        public async Task GetUserChangesAsync_Should_Read_Full_Profile_Of_Changed_Users_In_An_Incremental_Round()
        {
            var handler = new GraphTestHttpHandler()
                .Respond("/v1.0/users/delta()?$deltatoken=abc", $$"""
                    {
                      "@odata.deltaLink": "https://graph.test/v1.0/users/delta()?$deltatoken=def",
                      "value": [ { "id": "{{UserA}}", "jobTitle": "Vezető" } ]
                    }
                    """)
                .Respond($"/v1.0/users/{UserA}", $$"""
                    { "id": "{{UserA}}", "displayName": "Alfa Anna", "jobTitle": "Vezető", "accountEnabled": false, "userType": "Member" }
                    """);

            var directory = new MicrosoftGraphEntraUserDirectory(handler.CreateClient(), TenantId);

            var result = await directory.GetUserChangesAsync("https://graph.test/v1.0/users/delta()?$deltatoken=abc");

            Assert.IsFalse(result.IsFullSynchronization);
            Assert.AreEqual("https://graph.test/v1.0/users/delta()?$deltatoken=def", result.DeltaLink);

            var change = result.Changes.Single();
            Assert.AreEqual("Alfa Anna", change.Profile!.DisplayName);
            Assert.AreEqual("Vezető", change.Profile.JobTitle);
            Assert.IsFalse(change.Profile.IsAccountEnabled);
        }

        [TestMethod]
        public async Task GetUserChangesAsync_Should_Report_Changed_User_That_No_Longer_Exists_As_Removed()
        {
            var handler = new GraphTestHttpHandler()
                .Respond("/v1.0/users/delta()?$deltatoken=abc", $$"""
                    {
                      "@odata.deltaLink": "https://graph.test/v1.0/users/delta()?$deltatoken=def",
                      "value": [ { "id": "{{UserA}}", "jobTitle": "Vezető" } ]
                    }
                    """);

            var directory = new MicrosoftGraphEntraUserDirectory(handler.CreateClient(), TenantId);

            var result = await directory.GetUserChangesAsync("https://graph.test/v1.0/users/delta()?$deltatoken=abc");

            Assert.IsTrue(result.Changes.Single().IsRemoved);
        }

        [TestMethod]
        public async Task GetUserChangesAsync_Should_Throw_Expired_When_Graph_Returns_Gone()
        {
            var handler = new GraphTestHttpHandler()
                .Respond(
                    "/v1.0/users/delta()?$deltatoken=old",
                    """{ "error": { "code": "syncStateNotFound", "message": "expired" } }""",
                    HttpStatusCode.Gone);

            var directory = new MicrosoftGraphEntraUserDirectory(handler.CreateClient(), TenantId);

            await Assert.ThrowsExactlyAsync<EntraUserDeltaLinkExpiredException>(
                () => directory.GetUserChangesAsync("https://graph.test/v1.0/users/delta()?$deltatoken=old"));
        }
    }
}
