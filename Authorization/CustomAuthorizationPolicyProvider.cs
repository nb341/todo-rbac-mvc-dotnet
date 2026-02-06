using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using todoRefresher.Models.Entities;

namespace todoRefresher.Authorization;

public class CustomAuthorizationPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallbackPolicyProvider;

    public CustomAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        _fallbackPolicyProvider = new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
        _fallbackPolicyProvider.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
        _fallbackPolicyProvider.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        // Handle permission-based policies
        if (policyName.StartsWith("Permission:"))
        {
            var permissionName = policyName["Permission:".Length..];
            if (Enum.TryParse<Permission>(permissionName, out var permission))
            {
                var policy = new AuthorizationPolicyBuilder()
                    .AddRequirements(new PermissionRequirement(permission))
                    .Build();
                return Task.FromResult<AuthorizationPolicy?>(policy);
            }
        }

        // Handle role-based policies
        if (policyName.StartsWith("MinRole:"))
        {
            var roleName = policyName["MinRole:".Length..];
            if (Enum.TryParse<Role>(roleName, out var role))
            {
                var policy = new AuthorizationPolicyBuilder()
                    .AddRequirements(new MinimumRoleRequirement(role))
                    .Build();
                return Task.FromResult<AuthorizationPolicy?>(policy);
            }
        }

        return _fallbackPolicyProvider.GetPolicyAsync(policyName);
    }
}
