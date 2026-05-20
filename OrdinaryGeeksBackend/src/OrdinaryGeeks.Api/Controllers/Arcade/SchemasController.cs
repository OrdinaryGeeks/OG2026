using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Services.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

[ApiController]
[Route("api/arcade/v1/schemas")]
[AllowAnonymous]
public class SchemasController : ControllerBase
{
    private readonly IEnvelopeValidator _validator;

    public SchemasController(IEnvelopeValidator validator)
    {
        _validator = validator;
    }

    [HttpGet("envelope")]
    public IActionResult GetEnvelopeSchema()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "contracts", "envelope.schema.json");
        if (!System.IO.File.Exists(path)) return Problems.NotFound("Envelope schema");
        return PhysicalFile(path, "application/json");
    }

    [HttpGet("kinds")]
    public IActionResult ListKinds()
    {
        var kinds = _validator.KnownKinds
            .Select(k => new { kind = k, schemaUrl = $"/api/v1/schemas/kinds/{k}" })
            .ToList();
        return Ok(kinds);
    }

    [HttpGet("kinds/{kind}")]
    public IActionResult GetKindSchema(string kind)
    {
        if (!_validator.KnownKinds.Contains(kind)) return Problems.NotFound("Kind");
        var path = Path.Combine(AppContext.BaseDirectory, "contracts", "kinds", $"{kind}.schema.json");
        if (!System.IO.File.Exists(path)) return Problems.NotFound("Kind schema file");
        return PhysicalFile(path, "application/json");
    }
}
