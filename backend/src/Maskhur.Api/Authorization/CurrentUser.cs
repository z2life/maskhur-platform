using System.Security.Claims;
using Maskhur.Api.Common;

namespace Maskhur.Api.Authorization;

/// <summary>
/// Data-scope authorization. RBAC (permissions) says WHAT a user may do;
/// CurrentUser says WHERE (which business / branches). Services must call the Ensure* methods.
/// </summary>
public class CurrentUser
{
    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor accessor) => _principal = accessor.HttpContext?.User;

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated == true;
    public string? TokenType => _principal?.FindFirst(ClaimNames.TokenType)?.Value;
    public bool IsMember => TokenType == "member";
    public bool IsStaff => TokenType == "staff";

    public Guid? UserIdOrNull =>
        Guid.TryParse(_principal?.FindFirst(ClaimNames.Sub)?.Value, out var id) ? id : null;

    public Guid UserId => UserIdOrNull ?? throw new UnauthorizedException();

    /// <summary>Null for platform staff (Super Admin, Finance, Support...). Set for business-scoped staff.</summary>
    public Guid? BusinessId =>
        Guid.TryParse(_principal?.FindFirst(ClaimNames.BusinessId)?.Value, out var id) ? id : null;

    public IReadOnlyList<Guid> BranchIds => _principal?.FindAll(ClaimNames.BranchId)
        .Select(c => Guid.TryParse(c.Value, out var id) ? id : Guid.Empty)
        .Where(g => g != Guid.Empty).ToList() ?? new List<Guid>();

    public bool IsPlatformStaff => IsStaff && BusinessId is null;
    public bool IsBranchRestricted => BranchIds.Count > 0;

    public bool HasPermission(string code) => _principal?.HasClaim(ClaimNames.Permission, code) == true;

    public void EnsureBusinessAccess(Guid businessId)
    {
        if (IsPlatformStaff) return;
        if (BusinessId != businessId) throw new ForbiddenException();
    }

    /// <summary>
    /// Branch-restricted staff (Cashier, Branch Manager) must be assigned to the branch.
    /// Business managers are not branch-restricted: the service must also verify
    /// branch.BusinessId == CurrentUser.BusinessId.
    /// </summary>
    public void EnsureBranchAccess(Guid branchId)
    {
        if (IsPlatformStaff) return;
        if (IsBranchRestricted && !BranchIds.Contains(branchId)) throw new ForbiddenException();
    }
}
