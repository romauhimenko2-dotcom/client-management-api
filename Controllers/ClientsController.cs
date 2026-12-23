using FluentValidation;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using ProductManagement.API.DTOs;
using ProductManagement.API.Services;

namespace ProductManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientsController : ControllerBase
{
    private readonly IClientService _service;

    public ClientsController(IClientService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] ProductQuery query,
        [FromServices] IValidator<ProductQuery> validator)
    {
        await validator.ValidateAndThrowAsync(query);
        return Ok(await _service.GetAllAsync(query));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var client = await _service.GetByIdAsync(id);
        return Ok(client);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] ProductCreateDto dto,
        [FromServices] IValidator<ProductCreateDto> validator)
    {
        await validator.ValidateAndThrowAsync(dto);
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("slow")]
    [RequestTimeout(2000)]
    public async Task<IActionResult> GetSlow(CancellationToken ct)
    {
        await Task.Delay(5000, ct);
        return Ok(new { message = "Completed after 5 seconds" });
    }

    [HttpPost("{id:int}/contract")]
    public async Task<IActionResult> UploadContract(int id, IFormFile? file)
    {
        if (file is null) return BadRequest("File is required");

        var error = PdfValidator.Validate(file);
        if (error is not null) return BadRequest(error);

        var updated = await _service.SetContractAsync(id, file);
        if (!updated) return NotFound("Client not found");

        return NoContent(); // 204
    }

    [HttpGet("{id:int}/contract")]
    public async Task<IActionResult> DownloadContract(int id)
    {
        var contract = await _service.GetContractAsync(id);
        if (contract is null) return NotFound("Contract not found");

        return PhysicalFile(contract.Value.Path, "application/pdf", contract.Value.OriginalName);
    }

    [HttpDelete("{id:int}/contract")]
    public async Task<IActionResult> DeleteContract(int id)
    {
        var deleted = await _service.DeleteContractAsync(id);
        if (!deleted) return NotFound("Contract or client not found");

        return NoContent(); // 204
    }
}
