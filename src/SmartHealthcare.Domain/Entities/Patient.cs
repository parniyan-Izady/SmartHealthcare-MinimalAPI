using SmartHealthcare.Domain.Common;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Domain.Entities;

public class Patient : BaseEntity
{
    public Guid UserId { get; private set; }
    public string NationalCode { get; private set; } = default!;
    public DateTime DateOfBirth { get; private set; }
    public Gender Gender { get; private set; }
    public string? MedicalInsuranceNumber { get; private set; }
    public string? BloodGroup { get; private set; }

    public ICollection<Appointment> Appointments { get; private set; } = new List<Appointment>();

    private Patient() { }

    public Patient(Guid userId, string nationalCode, DateTime dateOfBirth, Gender gender, string? insuranceNumber = null, string? bloodGroup = null)
    {
        UserId = userId;
        NationalCode = nationalCode;
        DateOfBirth = dateOfBirth;
        Gender = gender;
        MedicalInsuranceNumber = insuranceNumber;
        BloodGroup = bloodGroup;
    }

    public void UpdateInsuranceAndBloodGroup(string? insuranceNumber, string? bloodGroup = null)
    {
        MedicalInsuranceNumber = insuranceNumber;
        if (bloodGroup != null)
        {
            BloodGroup = bloodGroup;
        }
        MarkUpdated();
    }
}
