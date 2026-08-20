namespace SmartHealthcare.Domain.Constants;

public static class AuthorizationPolicies
{
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireDoctor = "RequireDoctor";
    public const string RequirePatient = "RequirePatient";
    public const string RequireDoctorOrAdmin = "RequireDoctorOrAdmin";
    public const string RequirePatientOrAdmin = "RequirePatientOrAdmin";
    public const string RequireStaff = "RequireStaff"; // Doctor, Nurse, Receptionist, Admin
    public const string RequireAuthenticated = "RequireAuthenticated";
}
