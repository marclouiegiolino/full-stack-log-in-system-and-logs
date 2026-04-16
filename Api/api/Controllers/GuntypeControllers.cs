using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using GunsApi.GuntypeModules;

[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowAll")]
[Authorize(Policy = "StaffAndAbove")]
public class GunTypeController : ControllerBase
{
    private readonly IGuntypeRepository _repository;

    public GunTypeController(IGuntypeRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            return Ok(await _repository.GetAllAsync());
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] GunType gunType)
    {
        try
        {
            if (gunType == null)
                return BadRequest("Gun type data is required");

            await _repository.AddAsync(gunType);
            return CreatedAtAction(nameof(GetById), new { id = gunType.GunTypeId }, gunType);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(long id)
    {
        try
        {
            var gunType = await _repository.GetByIdAsync(id);

            if (gunType == null)
                return NotFound($"Gun type with ID {id} not found");

            return Ok(gunType);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] GunType gunType)
    {
        try
        {
            if (gunType == null)
                return BadRequest("Gun type data is required");

            if (gunType.GunTypeId == 0)
            {
                gunType.GunTypeId = id;
            }

            if (id != gunType.GunTypeId)
                return BadRequest("Route id does not match gunType_id in request body.");

            var existingGunType = await _repository.GetByIdAsync(id);
            if (existingGunType == null)
                return NotFound($"Gun type with ID {id} not found");

            await _repository.UpdateAsync(gunType);
            return Ok(gunType);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            var existingGunType = await _repository.GetByIdAsync(id);
            if (existingGunType == null)
                return NotFound($"Gun type with ID {id} not found");

            await _repository.DeleteAsync(id);
            return NoContent();
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpGet("Check_connection")]
    public IActionResult CheckConnection()
    {
        return Ok("Connection successful");
    }

    [HttpGet("paginated")]
    public async Task<IActionResult> GetPaginated(int pageNumber = 1, int pageSize = 10)
    {
        return Ok(await _repository.GetPaginatedAsync(pageNumber, pageSize));
    }
}