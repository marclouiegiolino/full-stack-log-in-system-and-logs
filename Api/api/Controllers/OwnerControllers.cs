using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GunsApi.OwnerModules;
using GunsApi.GunsModules;
using GunsApi.ActivityLogModules;
using GunsApi.SignalRHubs;
using Microsoft.AspNetCore.SignalR;

[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowAll")]
[Authorize(Policy = "AllUsers")]
public class OwnerController : ControllerBase
{
    private readonly IOwnerRepository _repository;
    private readonly IGunsRepository _gunsRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly IHubContext<DashboardHub> _hubContext;

    public OwnerController(
        IOwnerRepository repository, 
        IGunsRepository gunsRepository,
        IActivityLogRepository activityLogRepository,
        IHubContext<DashboardHub> hubContext)
    {
        _repository = repository;
        _gunsRepository = gunsRepository;
        _activityLogRepository = activityLogRepository;
        _hubContext = hubContext;
    }

    [HttpGet]
    [Authorize(Policy = "StaffAndAbove")]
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
    public async Task<IActionResult> Create([FromBody] Owner owner)
    {
        try
        {
            if (owner == null)
                return BadRequest("Owner data is required");

            if (await _repository.ExistsAsync(owner.OwnerId))
                return BadRequest($"Owner '{owner.OwnerId}' already exists");

            if (owner.GunId.HasValue && owner.GunId.Value != 0)
            {
                var gun = await _gunsRepository.GetByIdAsync(owner.GunId.Value);
                if (gun == null) return NotFound($"Gun with ID {owner.GunId.Value} not found.");
            }

            await _repository.AddAsync(owner);

            // Log activity
            var creatorIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var log = new ActivityLog
            {
                UserId = creatorIdClaim != null ? int.Parse(creatorIdClaim) : 0,
                UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
                Activity = "CREATED_OWNER",
                Modules = "Owners",
                Description = $"Created record for {owner.FirstName} {owner.LastName} ({owner.Department})",
                VisibilityLevel = "staff",
                UserAgent = Request.Headers["User-Agent"].ToString()
            };
            await _activityLogRepository.AddAsync(log);
            await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

            return CreatedAtAction(nameof(GetById), new { id = owner.OwnerId }, owner);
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
            var owner = await _repository.GetByIdAsync(id);
            if (owner == null)
                return NotFound($"Owner with ID {id} not found");
            return Ok(owner);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] Owner owner)
    {
        try
        {
            if (owner == null)
                return BadRequest("Owner data is required");

            if (owner.OwnerId == 0)
                owner.OwnerId = id;

            if (id != owner.OwnerId)
                return BadRequest("Route id does not match owner_id in request body.");

            var existingOwner = await _repository.GetByIdAsync(id);
            if (existingOwner == null)
                return NotFound($"Owner with ID {id} not found");

            if (owner.GunId.HasValue && owner.GunId.Value != 0)
            {
                var gun = await _gunsRepository.GetByIdAsync(owner.GunId.Value);
                if (gun == null) return NotFound($"Gun with ID {owner.GunId.Value} not found.");
            }

            await _repository.UpdateAsync(owner);

            // Log activity
            var updaterIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var log = new ActivityLog
            {
                UserId = updaterIdClaim != null ? int.Parse(updaterIdClaim) : 0,
                UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
                Activity = "UPDATED_OWNER",
                Modules = "Owners",
                Description = $"Updated record for {owner.FirstName} {owner.LastName}",
                VisibilityLevel = "staff",
                UserAgent = Request.Headers["User-Agent"].ToString()
            };
            await _activityLogRepository.AddAsync(log);
            await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

            return Ok(owner);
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
            var existingOwner = await _repository.GetByIdAsync(id);
            if (existingOwner == null)
                return NotFound($"Owner with ID {id} not found");
            if (await _repository.IsInUseAsync(id))
                return BadRequest($"Cannot delete owner with ID {id} as it is referenced by one or more guns");

            await _repository.DeleteAsync(id);

            // Log activity
            var deleterIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var log = new ActivityLog
            {
                UserId = deleterIdClaim != null ? int.Parse(deleterIdClaim) : 0,
                UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
                Activity = "DELETED_OWNER",
                Modules = "Owners",
                Description = $"Deleted owner record: {existingOwner.FirstName} {existingOwner.LastName}",
                VisibilityLevel = "staff",
                UserAgent = Request.Headers["User-Agent"].ToString()
            };
            await _activityLogRepository.AddAsync(log);
            await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

            return NoContent();
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyAssignments()
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(userIdClaim, out long userId))
                return Unauthorized("User identity could not be determined.");

            var records = await _repository.GetByUserIdAsync(userId);
            return Ok(records);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    [HttpGet("Check_connection")]
    public IActionResult CheckConnection() => Ok("Connection successful");

    [HttpGet("paginated")]
    public async Task<IActionResult> GetPaginated(int pageNumber = 1, int pageSize = 10)
    {
        return Ok(await _repository.GetPaginatedAsync(pageNumber, pageSize));
    }
}