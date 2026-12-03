using System.Text.Json;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.GetMe;

namespace SaaS.Behavioral.Tests;

public sealed class PlatformAuthorizationServiceTests
{
    private readonly PlatformAuthorizationService service = new();

    [Theory]
    [InlineData(PlatformRole.User, false, false, false, false)]
    [InlineData(PlatformRole.Support, true, false, false, false)]
    [InlineData(PlatformRole.Admin, true, true, true, true)]
    public void Permissions_Should_Match_The_Platform_Role_Matrix(
        PlatformRole role,
        bool canReadAcrossTenants,
        bool canWriteAcrossTenants,
        bool canManageUsers,
        bool canManageRoles)
    {
        var permissions = service.GetPermissions(role);

        Assert.Equal(role, permissions.Role);
        Assert.Equal(canReadAcrossTenants, permissions.CanReadAcrossTenants);
        Assert.Equal(canWriteAcrossTenants, permissions.CanWriteAcrossTenants);
        Assert.Equal(canManageUsers, permissions.CanManageUsers);
        Assert.Equal(canManageRoles, permissions.CanManageRoles);
        Assert.Equal(canReadAcrossTenants, service.HasAccess(role, PlatformAccessRequirement.ReadTenantData));
        Assert.Equal(canWriteAcrossTenants, service.HasAccess(role, PlatformAccessRequirement.WriteTenantData));
        Assert.Equal(canManageUsers, service.HasAccess(role, PlatformAccessRequirement.ManageUsers));
        Assert.Equal(canManageRoles, service.HasAccess(role, PlatformAccessRequirement.ManageRoles));
        Assert.Equal(role is PlatformRole.Support or PlatformRole.Admin,
            service.HasAccess(role, PlatformAccessRequirement.StartAssistedAccess));
    }

    [Fact]
    public void Unknown_Roles_And_Requirements_Should_Fail_Closed()
    {
        var unknownRole = (PlatformRole)999;
        var permissions = service.GetPermissions(unknownRole);

        Assert.Equal(PlatformRole.User, permissions.Role);
        Assert.False(permissions.CanReadAcrossTenants);
        Assert.False(permissions.CanWriteAcrossTenants);
        Assert.False(permissions.CanManageUsers);
        Assert.False(permissions.CanManageRoles);
        Assert.False(service.HasAccess(unknownRole, PlatformAccessRequirement.ReadTenantData));
        Assert.False(service.HasAccess(PlatformRole.Admin, (PlatformAccessRequirement)999));
    }

    [Fact]
    public void GetMe_Response_Should_Use_The_Web_Permission_Contract()
    {
        var response = GetMeResponse.FromProfile(new CurrentUserProfile(
            "admin-user",
            "Admin Person",
            "admin-user",
            "Admin Person",
            PlatformRole.Admin,
            "admin-user",
            "Admin Person",
            PlatformRole.Admin,
            false,
            null,
            null,
            service.GetPermissions(PlatformRole.Admin),
            []));

        var json = JsonSerializer.SerializeToElement(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal("Admin", json.GetProperty("platformRole").GetString());
        Assert.Equal("Admin Person", json.GetProperty("accountDisplayName").GetString());
        Assert.False(json.GetProperty("isAssisted").GetBoolean());
        Assert.Equal("admin-user", json.GetProperty("actor").GetProperty("userId").GetString());
        Assert.Equal("admin-user", json.GetProperty("effective").GetProperty("userId").GetString());
        var permissions = json.GetProperty("permissions");
        Assert.True(permissions.GetProperty("canManageRoles").GetBoolean());
        Assert.False(permissions.TryGetProperty("canImpersonateUsers", out _));
        Assert.False(permissions.TryGetProperty("platformRole", out _));
    }
}
