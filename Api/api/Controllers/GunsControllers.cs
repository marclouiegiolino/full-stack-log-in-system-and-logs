using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using GunsApi.GunsModules;
using GunsApi.ManufacturerModules;
using GunsApi.GuntypeModules;
using GunsApi.CaliberModules;
using GunsApi.ProductionYearModules;
using GunsApi.ActivityLogModules;
using GunsApi.SignalRHubs;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowAll")]
[Authorize(Policy = "AllUsers")]
public class GunsController : ControllerBase
{
    private readonly IGunsRepository _repository;
    private readonly IManufacturersRepository _manufacturerRepository;
    private readonly IGuntypeRepository _guntypeRepository;
    private readonly ICaliberRepository _caliberRepository;
    private readonly IProductionYearRepository _productionYearRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly IHubContext<DashboardHub> _hubContext;

    public GunsController(
        IGunsRepository repository,
        IManufacturersRepository manufacturerRepository,
        IGuntypeRepository guntypeRepository,
        ICaliberRepository caliberRepository,
        IProductionYearRepository productionYearRepository,
        IActivityLogRepository activityLogRepository,
        IHubContext<DashboardHub> hubContext)
    {
        _repository = repository;
        _manufacturerRepository = manufacturerRepository;
        _guntypeRepository = guntypeRepository;
        _caliberRepository = caliberRepository;
        _productionYearRepository = productionYearRepository;
        _activityLogRepository = activityLogRepository;
        _hubContext = hubContext;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Gun>>> GetAll()
    {
        return Ok(await _repository.GetAllAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Gun>> GetById(long id)
    {
        var gun = await _repository.GetByIdAsync(id);

        if (gun == null)
            return NotFound();

        return Ok(gun);
    }

    [HttpPost]
    public async Task<ActionResult<Gun>> Create(Gun gun)
    {
        
        if (gun.ManufacturerId <= 0)
        {
            return BadRequest("manufacturer_id is required and must be greater than 0.");
        }
        
        var manufacturer = await _manufacturerRepository.GetByIdAsync(gun.ManufacturerId);
        if (manufacturer == null)
            return BadRequest($"Manufacturer with ID {gun.ManufacturerId} does not exist.");

        if (gun.GunTypeId <= 0)
        {
            return BadRequest("gunType_id is required and must be greater than 0.");
        }
        
        var guntype = await _guntypeRepository.GetByIdAsync(gun.GunTypeId);
        if (guntype == null)
            return BadRequest($"GunType with ID {gun.GunTypeId} does not exist.");
        if (gun.CaliberId <= 0)
        {
            return BadRequest("caliber_id is required and must be greater than 0.");
        }
        
        var caliber = await _caliberRepository.GetByIdAsync(gun.CaliberId);
        if (caliber == null)
            return BadRequest($"Caliber with ID {gun.CaliberId} does not exist.");


        if (gun.ProductionYearId <= 0)
        {
            return BadRequest("productionYear_id is required and must be greater than 0.");
        }
        
        var prodYear = await _productionYearRepository.GetByIdAsync(gun.ProductionYearId);
        if (prodYear == null)
            return BadRequest($"ProductionYear with ID {gun.ProductionYearId} does not exist.");

        await _repository.AddAsync(gun);

        // Log activity
        var creatorIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var log = new ActivityLog
        {
            UserId = creatorIdClaim != null ? int.Parse(creatorIdClaim) : 0,
            UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
            Activity = "CREATED_GUN",
            Modules = "Guns",
            Description = $"Registered new firearm: {gun.GunName}",
            VisibilityLevel = "staff",
            UserAgent = Request.Headers["User-Agent"].ToString()
        };
        await _activityLogRepository.AddAsync(log);
        await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

        return CreatedAtAction(nameof(GetById), new { id = gun.GunId }, gun);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, Gun gun)
    {
        // If gun_id is not provided in body, use the route id
        if (gun.GunId == 0)
        {
            gun.GunId = id;
        }
        
        if (id != gun.GunId)
            return BadRequest("Route id does not match gun_id in request body.");

        var existingGun = await _repository.GetByIdAsync(id);

        if (existingGun == null)
            return NotFound();

     
        if (gun.ManufacturerId <= 0)
        {
            return BadRequest("manufacturer_id is required and must be greater than 0.");
        }
        
        var manufacturer = await _manufacturerRepository.GetByIdAsync(gun.ManufacturerId);
        if (manufacturer == null)
            return BadRequest($"Manufacturer with ID {gun.ManufacturerId} does not exist.");

    
        if (gun.GunTypeId <= 0)
        {
            return BadRequest("gunType_id is required and must be greater than 0.");
        }
        
        var guntype = await _guntypeRepository.GetByIdAsync(gun.GunTypeId);
        if (guntype == null)
            return BadRequest($"GunType with ID {gun.GunTypeId} does not exist.");

      
        if (gun.CaliberId <= 0)
        {
            return BadRequest("caliber_id is required and must be greater than 0.");
        }
        
        var caliber = await _caliberRepository.GetByIdAsync(gun.CaliberId);
        if (caliber == null)
            return BadRequest($"Caliber with ID {gun.CaliberId} does not exist.");

    
        if (gun.ProductionYearId <= 0)
        {
            return BadRequest("productionYear_id is required and must be greater than 0.");
        }
        
        var prodYear = await _productionYearRepository.GetByIdAsync(gun.ProductionYearId);
        if (prodYear == null)
            return BadRequest($"ProductionYear with ID {gun.ProductionYearId} does not exist.");

        await _repository.UpdateAsync(gun);

        // Log activity
        var updaterIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var log = new ActivityLog
        {
            UserId = updaterIdClaim != null ? int.Parse(updaterIdClaim) : 0,
            UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
            Activity = "UPDATED_GUN",
            Modules = "Guns",
            Description = $"Updated firearm details: {gun.GunName}",
            VisibilityLevel = "staff",
            UserAgent = Request.Headers["User-Agent"].ToString()
        };
        await _activityLogRepository.AddAsync(log);
        await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var gun = await _repository.GetByIdAsync(id);

        if (gun == null)
            return NotFound();

        await _repository.DeleteAsync(id);

        // Log activity
        var deleterIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var log = new ActivityLog
        {
            UserId = deleterIdClaim != null ? int.Parse(deleterIdClaim) : 0,
            UserRole = User.FindFirst("user_role_id")?.Value switch { "1" => "Admin", "2" => "Staff", _ => "User" },
            Activity = "DELETED_GUN",
            Modules = "Guns",
            Description = $"Removed firearm from system: {gun.GunName}",
            VisibilityLevel = "staff",
            UserAgent = Request.Headers["User-Agent"].ToString()
        };
        await _activityLogRepository.AddAsync(log);
        await _hubContext.Clients.Group("StaffContent").SendAsync("ReceiveActivityLog", log);

        return NoContent();
    }

    [HttpGet("paginated")]
    public async Task<IActionResult> GetPaginated(int pageNumber = 1, int pageSize = 10)
    {
        return Ok(await _repository.GetPaginatedAsync(pageNumber, pageSize));
    }

    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok("API running");
    }
}