using DbFirst.DTOs;
using DbFirst.Services;
using Microsoft.AspNetCore.Mvc;

namespace DbFirst.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PatientsController(IDbService dbService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search = null)
    {
        return Ok(await dbService.GetAllPatientsAsync(search));
    }

    [HttpPost("{pesel}/bedassignments")]
    public async Task<IActionResult> AssignBed(string pesel, AssignBedRequestDto request)
    {
        var result = await dbService.AssignBedAsync(pesel, request);
        if (result is null)
            return NotFound();

        return Created(string.Empty, result);
    }
}
