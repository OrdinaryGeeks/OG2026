using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Atelier.Dtos;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Atelier.Services;

namespace OrdinaryGeeks.Api.Controllers.Atelier;

[ApiController]
[Route("api/atelier/vendors")]
[Tags("Atelier · Vendors")]
public class VendorsController : ControllerBase
{
    private readonly AtelierDbContext _db;

    public VendorsController(AtelierDbContext db) { _db = db; }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<VendorDto>>> List(
        [FromQuery] string? craft, [FromQuery] string? location, CancellationToken ct)
    {
        var q = _db.Vendors.Include(v => v.Services).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(craft)) q = q.Where(v => v.Craft == craft);
        if (!string.IsNullOrWhiteSpace(location)) q = q.Where(v => v.Location == location);
        var rows = await q.OrderBy(v => v.Name).ToListAsync(ct);
        return rows.Select(v => v.ToDto()).ToList();
    }

    [HttpGet("{handle}")]
    public async Task<ActionResult<VendorDto>> Get(string handle, CancellationToken ct)
    {
        var v = await _db.Vendors.Include(x => x.Services).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Handle == handle, ct);
        return v is null ? NotFound() : v.ToDto();
    }
}
