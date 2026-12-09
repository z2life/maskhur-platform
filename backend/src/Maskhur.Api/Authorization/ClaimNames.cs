namespace Maskhur.Api.Authorization;

public static class ClaimNames
{
    public const string Sub = "sub";
    public const string TokenType = "token_type";   // member | staff | registration | mfa
    public const string Permission = "permission";
    public const string BusinessId = "business_id";
    public const string BranchId = "branch_id";
}

public static class Policies
{
    public const string Member = "Member";
    public const string Staff = "Staff";
}
