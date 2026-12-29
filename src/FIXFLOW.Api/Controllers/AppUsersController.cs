using FIXFLOW.BLL.Interfaces;
using FIXFLOW.Common.DTOs.AppUser;
using Microsoft.AspNetCore.Mvc;

namespace FIXFLOW.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppUsersController : ControllerBase
{
    private readonly IAppUserService _userService;

    public AppUsersController(IAppUserService userService)
    {
        _userService = userService;
    }

    // GET: api/AppUsers
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AppUserResponseDto>>> GetAll()
    {
        var users = await _userService.GetAllAsync();
        return Ok(users);
    }

    // GET: api/AppUsers/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<AppUserResponseDto>> GetById(string id)
    {
        var user = await _userService.GetByIdAsync(id);

        if (user == null)
            return NotFound(new { message = "User not found." });

        return Ok(user);
    }

    [HttpGet("by-Uname/{name}")]
    public async Task<ActionResult<AppUserResponseDto>> GetByName(string name)
    {
        var user = await _userService.GetByNameAsync(name);

        if (user == null)
            return NotFound(new { message = "User not found." });

        return Ok(user);
    }

    // POST: api/AppUsers
    [HttpPost]
    public async Task<ActionResult<AppUserResponseDto>> Create(
        CreateAppUserDto dto)
    {
        var (result, user) = await _userService.CreateAsync(dto);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = user!.Id },
            user);
    }

    // PUT: api/AppUsers/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id, UpdateAppUserDto dto)
    {
        var result = await _userService.UpdateAsync(id, dto);

        if (result == null)
            return NotFound(new { message = "User not found." });

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return NoContent();
    }

    // DELETE: api/AppUsers/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var result = await _userService.DeactivateAsync(id);

        if (result == null)
            return NotFound(new { message = "User not found." });

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return NoContent();
    }
}