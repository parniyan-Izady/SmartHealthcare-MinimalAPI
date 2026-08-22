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
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICacheService _cacheService;

    private static readonly TimeSpan DoctorsCacheTtl = TimeSpan.FromMinutes(5);

    public DoctorService(
        IDoctorRepository doctorRepository,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICacheService cacheService)
    {
        _doctorRepository = doctorRepository;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cacheService = cacheService;
    }

    public async Task<PagedResult<DoctorResponse>> GetPagedDoctorsAsync(
        DoctorQuery query,
        CancellationToken cancellationToken = default)
    {
        int pageNumber = query.Page > 0 ? query.Page : 1;
        int size = query.PageSize > 0 ? query.PageSize : 10;
        string effectiveSortBy = query.SortBy ?? "LastName";
        string effectiveSortOrder = query.SortOrder ?? "asc";

        string cacheKey = $"doctors:paged:spec_{query.Specialty ?? "all"}:q_{query.SearchTerm ?? "all"}:act_{query.IsActive?.ToString() ?? "all"}:p_{pageNumber}:sz_{size}:sb_{effectiveSortBy}:so_{effectiveSortOrder}";

        // 1. Check Cache (Cache-Aside: Try Cache first)
        var cachedData = await _cacheService.GetAsync<PagedResult<DoctorResponse>>(cacheKey, cancellationToken);
        if (cachedData is not null)
        {
            return cachedData;
        }

        // 2. Cache Miss: Fetch from SQL Server / Repository
        var (items, totalCount) = await _doctorRepository.GetPagedDoctorsAsync(query, cancellationToken);

        var userIds = items.Select(d => d.UserId).Distinct();
        var usersMap = await _identityService.GetUsersDetailsAsync(userIds, cancellationToken);

        var dtos = items.Select(d =>
        {
            usersMap.TryGetValue(d.UserId, out var user);
            return new DoctorResponse(
                d.Id,
                d.UserId,
                user?.FullName ?? "Unknown",
                user?.Email ?? string.Empty,
                d.MedicalLicenseNumber,
                d.MedicalSpecialty,
                d.ConsultationFee,
                d.OfficeAddress,
                user?.IsActive ?? true);
        }).ToList();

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
        if (doctors.Count == 0) return Array.Empty<DoctorResponse>();

        var userIds = doctors.Select(d => d.UserId).Distinct();
        var usersMap = await _identityService.GetUsersDetailsAsync(userIds, cancellationToken);

        return doctors.Select(d =>
        {
            usersMap.TryGetValue(d.UserId, out var user);
            return new DoctorResponse(
                d.Id,
                d.UserId,
                user?.FullName ?? "Unknown",
                user?.Email ?? string.Empty,
                d.MedicalLicenseNumber,
                d.MedicalSpecialty,
                d.ConsultationFee,
                d.OfficeAddress,
                user?.IsActive ?? true);
        }).ToList();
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

        var user = await _identityService.GetUserDetailsAsync(doctor.UserId, cancellationToken);

        var response = new DoctorResponse(
            doctor.Id,
            doctor.UserId,
            user?.FullName ?? "Unknown",
            user?.Email ?? string.Empty,
            doctor.MedicalLicenseNumber,
            doctor.MedicalSpecialty,
            doctor.ConsultationFee,
            doctor.OfficeAddress,
            user?.IsActive ?? true);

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

        var emailExists = await _identityService.EmailExistsAsync(request.Email, cancellationToken);
        if (emailExists)
        {
            throw new DomainException($"Email '{request.Email}' is already registered.");
        }

        var (succeeded, userId, errors) = await _identityService.CreateUserAsync(
            request.Email,
            request.Password,
            request.FirstName,
            request.LastName,
            UserRole.Doctor.ToString(),
            cancellationToken);

        if (!succeeded)
        {
            var errorMsg = string.Join(", ", errors);
            throw new DomainException($"Failed to create user account: {errorMsg}");
        }

        try
        {
            var doctor = new Doctor(userId, request.MedicalLicenseNumber, request.MedicalSpecialty, request.ConsultationFee, request.OfficeAddress);
            await _doctorRepository.AddAsync(doctor, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Invalidate default doctor list cache
            await _cacheService.RemoveAsync("doctors:paged:spec_all:q_all:act_all:p_1:sz_10:sb_LastName:so_asc", cancellationToken);

            return new DoctorResponse(
                doctor.Id,
                doctor.UserId,
                $"{request.FirstName} {request.LastName}".Trim(),
                request.Email,
                doctor.MedicalLicenseNumber,
                doctor.MedicalSpecialty,
                doctor.ConsultationFee,
                doctor.OfficeAddress,
                true);
        }
        catch
        {
            await _identityService.DeleteUserAsync(userId, cancellationToken);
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
        if (!string.IsNullOrWhiteSpace(request.FirstName) || !string.IsNullOrWhiteSpace(request.LastName))
        {
            await _identityService.UpdateUserNameAsync(doctor.UserId, request.FirstName, request.LastName, cancellationToken);
        }

        _doctorRepository.Update(doctor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate specific doctor cache & default list
        await _cacheService.RemoveAsync($"doctors:id_{id}", cancellationToken);
        await _cacheService.RemoveAsync("doctors:paged:spec_all:q_all:act_all:p_1:sz_10:sb_LastName:so_asc", cancellationToken);

        var user = await _identityService.GetUserDetailsAsync(doctor.UserId, cancellationToken);

        return new DoctorResponse(
            doctor.Id,
            doctor.UserId,
            user?.FullName ?? "Unknown",
            user?.Email ?? string.Empty,
            doctor.MedicalLicenseNumber,
            doctor.MedicalSpecialty,
            doctor.ConsultationFee,
            doctor.OfficeAddress,
            user?.IsActive ?? true);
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
        await _identityService.SetUserActiveStatusAsync(doctor.UserId, false, cancellationToken);

        _doctorRepository.Update(doctor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate specific doctor cache & default list
        await _cacheService.RemoveAsync($"doctors:id_{id}", cancellationToken);
        await _cacheService.RemoveAsync("doctors:paged:spec_all:q_all:act_all:p_1:sz_10:sb_LastName:so_asc", cancellationToken);

        return true;
    }
}
