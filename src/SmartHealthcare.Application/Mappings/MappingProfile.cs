using AutoMapper;
using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Application.DTOs.Doctor;
using SmartHealthcare.Application.DTOs.Patient;
using SmartHealthcare.Domain.Entities;

namespace SmartHealthcare.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // 1. Patient Mappings
        CreateMap<Patient, PatientResponse>()
            .ForMember(dest => dest.FullName, opt => opt.Ignore())
            .ForMember(dest => dest.Email, opt => opt.Ignore())
            .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender.ToString()));

        // 2. Doctor Mappings
        CreateMap<Doctor, DoctorResponse>()
            .ForMember(dest => dest.FullName, opt => opt.Ignore())
            .ForMember(dest => dest.Email, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore());

        // 3. Appointment Mappings
        CreateMap<Appointment, AppointmentResponse>()
            .ForMember(dest => dest.PatientName, opt => opt.Ignore())
            .ForMember(dest => dest.DoctorName, opt => opt.Ignore())
            .ForMember(dest => dest.StartUtc, opt => opt.MapFrom(src => src.AppointmentStartUtc))
            .ForMember(dest => dest.EndUtc, opt => opt.MapFrom(src => src.AppointmentEndUtc))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));
    }
}

