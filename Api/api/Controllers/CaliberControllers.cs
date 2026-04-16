using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using GunsApi.CaliberModules;

[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowAll")]
[Authorize(Policy = "StaffAndAbove")]
public class CaliberController : ControllerBase
{
	private readonly ICaliberRepository _repository;

	public CaliberController(ICaliberRepository repository)
	{
		_repository = repository;
	}

	[HttpGet]
	public async Task<IActionResult> GetAll()
	{
		try
		{
			var calibers = await _repository.GetAllAsync();
			return Ok(calibers);
		}
		catch (Exception ex)
		{
			return StatusCode(500, $"Internal server error: {ex.Message}");
		}
	}

	[HttpPost]
	public async Task<IActionResult> Create([FromBody] Caliber entity)
	{
		try
		{
			if (entity == null)
				return BadRequest("Caliber data is required");

			await _repository.AddAsync(entity);
			return CreatedAtAction(nameof(GetById), new { id = entity.CaliberId }, entity);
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
			var caliber = await _repository.GetByIdAsync(id);

			if (caliber == null)
				return NotFound($"Caliber with ID {id} not found");

			return Ok(caliber);
		}
		catch (Exception ex)
		{
			return StatusCode(500, $"Internal server error: {ex.Message}");
		}
	}

	[HttpPut("{id}")]
	public async Task<IActionResult> Update(long id, [FromBody] Caliber caliber)
	{
		try
		{
			if (caliber == null)
				return BadRequest("Caliber data is required");

			if (caliber.CaliberId == 0)
			{
				caliber.CaliberId = id;
			}

			if (id != caliber.CaliberId)
				return BadRequest("Route id does not match caliber_id in request body.");

			var existingCaliber = await _repository.GetByIdAsync(id);
			if (existingCaliber == null)
				return NotFound($"Caliber with ID {id} not found");

			await _repository.UpdateAsync(caliber);
			return Ok(caliber);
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
			var existingCaliber = await _repository.GetByIdAsync(id);
			if (existingCaliber == null)
				return NotFound($"Caliber with ID {id} not found");

			if (await _repository.IsInUseAsync(id))
				return BadRequest($"Cannot delete caliber with ID {id} as it is currently referenced by one or more guns");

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
