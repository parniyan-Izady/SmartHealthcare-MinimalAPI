using AutoMapper;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class DoctorService : IDoctorService
{
    private readonly IDoctorRepository _doctorRepository;
    private readonly IIdentityService _identityService;
    private readonly IApplicationDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public DoctorService(
        IDoctorRepository doctorRepository,
        IIdentityService identityService,
        IApplicationDbContext dbContext,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _doctorRepository = doctorRepository;
        _identityService = identityService;
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<DoctorResponse>> GetPagedDoctorsAsync(
        string? specialty,
        string? searchTerm,
        bool? isActive,
        int page,
        int pageSize,
        string? sortBy,
        string? sortOrder,
        CancellationToken cancellationToken = default)
    {
        int pageNumber = page > 0 ? page : 1;
        int size = pageSize > 0 ? pageSize : 10;

        var (items, totalCount) = await _doctorRepository.GetPagedDoctorsAsync(
            specialty,
            searchTerm,
            isActive,
            pageNumber,
            size,
            sortBy ?? "LastName",
            sortOrder ?? "asc",
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<DoctorResponse>>(items);
        return new PagedResult<DoctorResponse>(dtos, totalCount, pageNumber, size);
    }

    public async Task<IReadOnlyList<DoctorResponse>> SearchBySpecialtyAsync(
        string specialty,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(specialty))
        {
            return Array.Empty<DoctorResponse>();
        }

        var doctors = await _doctorRepository.SearchBySpecialtyAsync(specialty, cancellationToken);
        return _mapper.Map<IReadOnlyList<DoctorResponse>>(doctors);
    }

    public async Task<DoctorResponse?> GetDoctorByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _doctorRepository.GetWithDetailsAsync(id, cancellationToken);
        if (doctor is null)
        {
            return null;
        }

        return _mapper.Map<DoctorResponse>(doctor);
    }

    public async Task<DoctorResponse> CreateDoctorAsync(
        CreateDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingDoctor = await _doctorRepository.GetByLicenseNumberAsync(request.MedicalLicenseNumber, cancellationToken);
        if (existingDoctor is not null)
        {
            throw new DomainException("Doctor with this medical license number already exists.");
        }

        var (succeeded, identityUserId, errors) = await _identityService.CreateIdentityUserAsync(request.Email, request.Password, cancellationToken);
        if (!succeeded)
        {
            var errorMsg = string.Join(", ", errors);
            throw new DomainException($"Failed to create user account: {errorMsg}");
        }

        try
        {
            var user = new User(request.FirstName, request.LastName, request.Email, UserRole.Doctor, identityUserId);
            _dbContext.Users.Add(user);

            var doctor = new Doctor(user.Id, request.MedicalLicenseNumber, request.MedicalSpecialty, request.ConsultationFee, request.OfficeAddress);
            await _doctorRepository.AddAsync(doctor, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Re-fetch or pass user details to mapper
            return _mapper.Map<DoctorResponse>(doctor);
        }
        catch
        {
            await _identityService.DeleteIdentityUserAsync(identityUserId, cancellationToken);
            throw;
        }
    }

    public async Task<DoctorResponse?> UpdateDoctorAsync(
        Guid id,
        UpdateDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _doctorRepository.GetWithDetailsAsync(id, cancellationToken);
        if (doctor is null)
        {
            return null;
        }

        // Domain construction / entity property update
        typeof(Doctor).GetProperty(nameof(Doctor.MedicalSpecialty))?.SetValue(doctor, request.MedicalSpecialty);
        typeof(Doctor).GetProperty(nameof(Doctor.ConsultationFee))?.SetValue(doctor, request.ConsultationFee);
        typeof(Doctor).GetProperty(nameof(Doctor.OfficeAddress))?.SetValue(doctor, request.OfficeAddress);
        doctor.MarkUpdated();

        // Update User name if provided
        if (doctor.User is not null)
        {
            typeof(User).GetProperty(nameof(User.FirstName))?.SetValue(doctor.User, request.FirstName);
            typeof(User).GetProperty(nameof(User.LastName))?.SetValue(doctor.User, request.LastName);
            doctor.User.MarkUpdated();
        }

        _doctorRepository.Update(doctor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<DoctorResponse>(doctor);
    }

    public async Task<bool> DeleteDoctorAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _doctorRepository.GetByIdAsync(id, cancellationToken);
        if (doctor is null)
        {
            return false;
        }

        doctor.SoftDelete();
        _doctorRepository.Update(doctor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
