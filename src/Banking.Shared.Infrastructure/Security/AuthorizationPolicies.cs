namespace Banking.Shared.Infrastructure.Security;

/// <summary>Named authorization policies reused by endpoints across modules.</summary>
public static class AuthorizationPolicies
{
    public const string TellerOrCustomerOwner = "TellerOrCustomerOwner";
    public const string TellerOrAccountOwner = "TellerOrAccountOwner";
}
