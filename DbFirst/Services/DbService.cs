using DbFirst.Data;
using DbFirst.DTOs;
using DbFirst.Models;
using Microsoft.EntityFrameworkCore;

namespace DbFirst.Services;

public class DbService(DbfirstContext db) : IDbService
{
    public async Task<IEnumerable<PatientDto>> GetAllPatientsAsync(string? search = null)
    {
        var query = db.Patients.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p =>
                p.FirstName.Contains(search) ||
                p.LastName.Contains(search));

        var patients = await query
            .Include(p => p.Admissions).ThenInclude(a => a.Ward)
            .Include(p => p.BedAssignments).ThenInclude(ba => ba.Bed).ThenInclude(b => b.BedType)
            .Include(p => p.BedAssignments).ThenInclude(ba => ba.Bed).ThenInclude(b => b.Room).ThenInclude(r => r.Ward)
            .ToListAsync();

        return patients.Select(MapToPatientDto);
    }

    public async Task<BedAssignmentDto?> AssignBedAsync(string pesel, AssignBedRequestDto request)
    {
        var patientExists = await db.Patients.AnyAsync(p => p.Pesel == pesel);
        if (!patientExists)
            return null;

        var bed = await db.Beds
            .Include(b => b.BedType)
            .Include(b => b.Room).ThenInclude(r => r.Ward)
            .Where(b =>
                b.BedType.Name == request.BedType &&
                b.Room.Ward.Name == request.Ward &&
                !b.BedAssignments.Any(ba =>
                    (ba.To == null || ba.To > request.From) &&
                    (request.To == null || request.To > ba.From)))
            .FirstOrDefaultAsync();

        if (bed == null)
            return null;

        var assignment = new BedAssignment
        {
            PatientPesel = pesel,
            BedId = bed.Id,
            From = request.From,
            To = request.To
        };

        db.BedAssignments.Add(assignment);
        await db.SaveChangesAsync();

        return new BedAssignmentDto
        {
            Id = assignment.Id,
            From = assignment.From,
            To = assignment.To,
            Bed = new BedDto
            {
                Id = bed.Id,
                BedType = new BedTypeDto
                {
                    Id = bed.BedType.Id,
                    Name = bed.BedType.Name,
                    Description = bed.BedType.Description
                },
                Room = new RoomDto
                {
                    Id = bed.Room.Id,
                    HasTv = bed.Room.HasTv,
                    Ward = new WardDto
                    {
                        Id = bed.Room.Ward.Id,
                        Name = bed.Room.Ward.Name,
                        Description = bed.Room.Ward.Description
                    }
                }
            }
        };
    }

    private static PatientDto MapToPatientDto(Patient p) => new PatientDto
    {
            Pesel = p.Pesel,
            FirstName = p.FirstName,
            LastName = p.LastName,
            Age = p.Age,
            Sex = p.Sex ? "Male" : "Female",
            Admissions = p.Admissions.Select(a => new AdmissionDto
            {
                Id = a.Id,
                AdmissionDate = a.AdmissionDate,
                DischargeDate = a.DischargeDate,
                Ward = new WardDto
                {
                    Id = a.Ward.Id,
                    Name = a.Ward.Name,
                    Description = a.Ward.Description
                }
            }).ToList(),
            BedAssignments = p.BedAssignments.Select(ba => new BedAssignmentDto
            {
                Id = ba.Id,
                From = ba.From,
                To = ba.To,
                Bed = new BedDto
                {
                    Id = ba.Bed.Id,
                    BedType = new BedTypeDto
                    {
                        Id = ba.Bed.BedType.Id,
                        Name = ba.Bed.BedType.Name,
                        Description = ba.Bed.BedType.Description
                    },
                    Room = new RoomDto
                    {
                        Id = ba.Bed.Room.Id,
                        HasTv = ba.Bed.Room.HasTv,
                        Ward = new WardDto
                        {
                            Id = ba.Bed.Room.Ward.Id,
                            Name = ba.Bed.Room.Ward.Name,
                            Description = ba.Bed.Room.Ward.Description
                        }
                    }
                }
            }).ToList()
        };
}
