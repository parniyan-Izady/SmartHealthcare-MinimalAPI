namespace SmartHealthcare.Api.Auth;

public static class AuthorizationPolicies
{
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireDoctor = "RequireDoctor";
    public const string RequirePatient = "RequirePatient";
    public const string RequireDoctorOrAdmin = "RequireDoctorOrAdmin";
    public const string RequirePatientOrAdmin = "RequirePatientOrAdmin";
    public const string RequireReceptionOrAdmin = "RequireReceptionOrAdmin";
    public const string RequireBookingRoles = "RequireBookingRoles";
    public const string RequireStaff = "RequireStaff";
    public const string RequireAuthenticated = "RequireAuthenticated";
}
