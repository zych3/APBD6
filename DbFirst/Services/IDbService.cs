using DbFirst.DTOs;

namespace DbFirst.Services;

public interface IDbService
{
    Task<IEnumerable<PatientDto>> GetAllPatientsAsync(string? search = null);
    Task<BedAssignmentDto?> AssignBedAsync(string pesel, AssignBedRequestDto request);
}
