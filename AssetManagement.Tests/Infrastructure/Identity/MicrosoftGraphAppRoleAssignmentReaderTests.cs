using AssetManagement.Infrastructure.Identity.UserSynchronization;

namespace AssetManagement.Tests.Infrastructure.Identity
{
    [TestClass]
    public sealed class MicrosoftGraphAppRoleAssignmentReaderTests
    {
        private const string AppId = "aaaaaaaa-0000-0000-0000-000000000001";
        private const string ServicePrincipalId = "bbbbbbbb-0000-0000-0000-000000000002";
        private const string CentralRoleId = "cccccccc-0000-0000-0000-000000000001";
        private const string HotlineRoleId = "cccccccc-0000-0000-0000-000000000002";
        private const string GroupId = "dddddddd-0000-0000-0000-000000000001";
        private static readonly Guid DirectUser = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid GroupUser1 = Guid.Parse("22222222-2222-2222-2222-222222222222");
        private static readonly Guid GroupUser2 = Guid.Parse("33333333-3333-3333-3333-333333333333");

        private static GraphTestHttpHandler CreateHandler()
        {
            return new GraphTestHttpHandler()
                .Respond($"/v1.0/servicePrincipals(appId='{AppId}')", $$"""
                    {
                      "id": "{{ServicePrincipalId}}",
                      "appRoles": [
                        { "id": "{{CentralRoleId}}", "value": "CentralUser", "isEnabled": true },
                        { "id": "{{HotlineRoleId}}", "value": "HotlineAgent", "isEnabled": true }
                      ]
                    }
                    """)
                .Respond($"/v1.0/servicePrincipals/{ServicePrincipalId}/appRoleAssignedTo?", $$"""
                    {
                      "@odata.nextLink": "https://graph.test/v1.0/servicePrincipals/{{ServicePrincipalId}}/appRoleAssignedTo?$skiptoken=2",
                      "value": [
                        { "principalId": "{{DirectUser}}", "principalType": "User", "appRoleId": "{{CentralRoleId}}" },
                        { "principalId": "{{GroupUser2}}", "principalType": "User", "appRoleId": "00000000-0000-0000-0000-000000000000" }
                      ]
                    }
                    """)
                .Respond($"/v1.0/servicePrincipals/{ServicePrincipalId}/appRoleAssignedTo?$skiptoken=2", $$"""
                    {
                      "value": [
                        { "principalId": "{{GroupId}}", "principalType": "Group", "appRoleId": "{{HotlineRoleId}}" }
                      ]
                    }
                    """)
                .Respond($"/v1.0/groups/{GroupId}/transitiveMembers/graph.user", $$"""
                    { "value": [ { "id": "{{GroupUser1}}" }, { "id": "{{DirectUser}}" } ] }
                    """);
        }

        [TestMethod]
        public async Task GetUserRoleValuesAsync_Should_Combine_Direct_And_Group_Assignments()
        {
            var reader = new MicrosoftGraphAppRoleAssignmentReader(CreateHandler().CreateClient(), AppId);

            var roles = await reader.GetUserRoleValuesAsync();

            CollectionAssert.AreEquivalent(new[] { "CentralUser", "HotlineAgent" }, roles[DirectUser].ToArray());
            CollectionAssert.AreEquivalent(new[] { "HotlineAgent" }, roles[GroupUser1].ToArray());
            Assert.IsFalse(roles.ContainsKey(GroupUser2), "The default access role must be ignored.");
        }

        [TestMethod]
        public async Task GetUserRoleValuesAsync_Should_Throw_When_Service_Principal_Is_Missing()
        {
            var reader = new MicrosoftGraphAppRoleAssignmentReader(new GraphTestHttpHandler().CreateClient(), AppId);

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => reader.GetUserRoleValuesAsync());
        }

        [TestMethod]
        public async Task GetUserRoleValuesAsync_Should_Throw_When_Application_Client_Id_Is_Missing()
        {
            var reader = new MicrosoftGraphAppRoleAssignmentReader(new GraphTestHttpHandler().CreateClient(), "");

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => reader.GetUserRoleValuesAsync());
        }
    }
}
