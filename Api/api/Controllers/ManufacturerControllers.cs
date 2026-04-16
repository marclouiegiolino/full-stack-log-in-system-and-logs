using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using GunsApi.ManufacturerModules;

[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowAll")]
[Authorize(Policy = "StaffAndAbove")]
public class ManufacturerController : ControllerBase
{
    private readonly IManufacturersRepository _repository;

    public ManufacturerController(IManufacturersRepository repository)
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
    public async Task<IActionResult> Create([FromBody] Manufacturer manufacturer)
    {
        try
        {
            if (manufacturer == null)
                return BadRequest("Manufacturer data is required");

            if (await _repository.ExistsAsync(manufacturer.ManufacturerName))
                return BadRequest($"Manufacturer '{manufacturer.ManufacturerName}' already exists");

            await _repository.AddAsync(manufacturer);
            return CreatedAtAction(nameof(GetById), new { id = manufacturer.ManufacturerId }, manufacturer);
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
            var manufacturer = await _repository.GetByIdAsync(id);

            if (manufacturer == null)
                return NotFound($"Manufacturer with ID {id} not found");

            return Ok(manufacturer);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] Manufacturer manufacturer)
    {
        try
        {
            if (manufacturer == null)
                return BadRequest("Manufacturer data is required");

            if (manufacturer.ManufacturerId == 0)
            {
                manufacturer.ManufacturerId = id;
            }

            if (id != manufacturer.ManufacturerId)
                return BadRequest("Route id does not match manufacturer_id in request body.");

            var existingManufacturer = await _repository.GetByIdAsync(id);
            if (existingManufacturer == null)
                return NotFound($"Manufacturer with ID {id} not found");

            await _repository.UpdateAsync(manufacturer);
            return Ok(manufacturer);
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
            var existingManufacturer = await _repository.GetByIdAsync(id);
            if (existingManufacturer == null)
                return NotFound($"Manufacturer with ID {id} not found");

            if (await _repository.IsInUseAsync(id))
                return BadRequest($"Cannot delete manufacturer with ID {id} as it is currently referenced by one or more guns");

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