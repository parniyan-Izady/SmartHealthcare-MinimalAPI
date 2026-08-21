using AutoMapper;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Common;
using SmartHealthcare.Application.DTOs.Doctor;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class DoctorService : IDoctorService
{
    private readonly IDoctorRepository _doctorRepository;
    private readonly IUserRepository _userRepository;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICacheService _cacheService;

    private static readonly TimeSpan DoctorsCacheTtl = TimeSpan.FromMinutes(5);

    public DoctorService(
        IDoctorRepository doctorRepository,
        IUserRepository userRepository,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICacheService cacheService)
    {
        _doctorRepository = doctorRepository;
        _userRepository = userRepository;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cacheService = cacheService;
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
        string effectiveSortBy = sortBy ?? "LastName";
        string effectiveSortOrder = sortOrder ?? "asc";

        string cacheKey = $"doctors:paged:spec_{specialty ?? "all"}:q_{searchTerm ?? "all"}:act_{isActive?.ToString() ?? "all"}:p_{pageNumber}:sz_{size}:sb_{effectiveSortBy}:so_{effectiveSortOrder}";

        // 1. Check Cache (Cache-Aside: Try Cache first)
        var cachedData = await _cacheService.GetAsync<PagedResult<DoctorResponse>>(cacheKey, cancellationToken);
        if (cachedData is not null)
        {
            return cachedData;
        }

        // 2. Cache Miss: Fetch from SQL Server / Repository
        var (items, totalCount) = await _doctorRepository.GetPagedDoctorsAsync(
            specialty,
            searchTerm,
            isActive,
            pageNumber,
            size,
            effectiveSortBy,
            effectiveSortOrder,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<DoctorResponse>>(items);
        var result = new PagedResult<DoctorResponse>(dtos, totalCount, pageNumber, size);

        // 3. Store in Cache with TTL
        await _cacheService.SetAsync(cacheKey, result, DoctorsCacheTtl, cancellationToken);

        return result;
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
        string cacheKey = $"doctors:id_{id}";
        var cachedDoctor = await _cacheService.GetAsync<DoctorResponse>(cacheKey, cancellationToken);
        if (cachedDoctor is not null)
        {
            return cachedDoctor;
        }

        var doctor = await _doctorRepository.GetWithDetailsAsync(id, cancellationToken);
        if (doctor is null)
        {
            return null;
        }

        var response = _mapper.Map<DoctorResponse>(doctor);
        await _cacheService.SetAsync(cacheKey, response, DoctorsCacheTtl, cancellationToken);
        return response;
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
            await _userRepository.AddAsync(user, cancellationToken);

            var doctor = new Doctor(user.Id, request.MedicalLicenseNumber, request.MedicalSpecialty, request.ConsultationFee, request.OfficeAddress);
            await _doctorRepository.AddAsync(doctor, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Invalidate default doctor list cache
            await _cacheService.RemoveAsync("doctors:paged:spec_all:q_all:act_all:p_1:sz_10:sb_LastName:so_asc", cancellationToken);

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

        // Invalidate specific doctor cache & default list
        await _cacheService.RemoveAsync($"doctors:id_{id}", cancellationToken);
        await _cacheService.RemoveAsync("doctors:paged:spec_all:q_all:act_all:p_1:sz_10:sb_LastName:so_asc", cancellationToken);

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

        // Invalidate specific doctor cache & default list
        await _cacheService.RemoveAsync($"doctors:id_{id}", cancellationToken);
        await _cacheService.RemoveAsync("doctors:paged:spec_all:q_all:act_all:p_1:sz_10:sb_LastName:so_asc", cancellationToken);

        return true;
    }
}
