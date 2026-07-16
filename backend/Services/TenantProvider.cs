using System.Security.Claims;

namespace POSModern.Api.Services;

public interface ITenantProvider
{
    int? TenantId { get; }
    bool IsPlatformAdmin { get; }
}

/// <summary>Resolves the current tenant from the authenticated user's JWT claims.</summary>
public class TenantProvider : ITenantProvider
{
    public int? TenantId { get; }
    public bool IsPlatformAdmin { get; }

    public TenantProvider(IHttpContextAccessor accessor)
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            var tid = user.FindFirstValue("tenantId");
            if (int.TryParse(tid, out var parsed)) TenantId = parsed;
            IsPlatformAdmin = user.FindFirstValue("platformAdmin") == "true";
        }
    }
}
