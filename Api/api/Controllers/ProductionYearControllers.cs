using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using GunsApi.ProductionYearModules;

[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowAll")]
[Authorize(Policy = "AllUsers")]
public class ProductionYearController : ControllerBase
{
    private readonly IProductionYearRepository _repository;

    public ProductionYearController(IProductionYearRepository repository)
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
    public async Task<IActionResult> Create([FromBody] ProductionYear productionYear)
    {
        try
        {
            if (productionYear == null)
                return BadRequest("Production year data is required");

            await _repository.AddAsync(productionYear);
            return CreatedAtAction(nameof(GetById), new { id = productionYear.ProductionYearId }, productionYear);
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
            var productionYear = await _repository.GetByIdAsync(id);

            if (productionYear == null)
                return NotFound($"Production year with ID {id} not found");

            return Ok(productionYear);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] ProductionYear productionYear)
    {
        try
        {
            if (productionYear == null)
                return BadRequest("Production year data is required");

            if (productionYear.ProductionYearId == 0)
            {
                productionYear.ProductionYearId = id;
            }

            if (id != productionYear.ProductionYearId)
                return BadRequest("Route id does not match productionYear_id in request body.");

            var existingProductionYear = await _repository.GetByIdAsync(id);
            if (existingProductionYear == null)
                return NotFound($"Production year with ID {id} not found");

            await _repository.UpdateAsync(productionYear);
            return Ok(productionYear);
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
            var existingProductionYear = await _repository.GetByIdAsync(id);
            if (existingProductionYear == null)
                return NotFound($"Production year with ID {id} not found");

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