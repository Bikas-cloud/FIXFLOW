using FIXFLOW.BLL.Interfaces;
using FIXFLOW.BLL.Mapping;
using FIXFLOW.Common.DTOs.AppUser;
using FIXFLOW.DAL.Data;
using FIXFLOW.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FIXFLOW.BLL.Services;

public class AppUserService : IAppUserService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _context;

    public AppUserService(
        UserManager<AppUser> userManager,
        AppDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public async Task<IEnumerable<AppUserResponseDto>> GetAllAsync()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .OrderBy(u => u.FullName)
            .ToListAsync();

        return users.Select(AppUserMapper.ToResponseDto);
    }

    public async Task<AppUserResponseDto?> GetByIdAsync(string id)
    {
        var user = await _userManager.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == id);

        return user == null
            ? null
            : AppUserMapper.ToResponseDto(user);
    }
    public async Task<AppUserResponseDto?> GetByNameAsync(string name)
    {
        var user = await _userManager.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.FullName.ToLower() == name.ToLower() 
                || u.FullName.ToLower() == name.ToLower());
        return user == null
            ? null
            : AppUserMapper.ToResponseDto(user);
    }
    public async Task<(IdentityResult Result, AppUserResponseDto? User)>
        CreateAsync(CreateAppUserDto dto)
    {   
        if (dto.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments
                .AnyAsync(d =>
                    d.DepartmentId == dto.DepartmentId &&
                    d.IsActive);

            if (!departmentExists)
            {
                return (
                    IdentityResult.Failed(new IdentityError
                    {
                        Description = "Selected department does not exist or is inactive."
                    }),
                    null
                );
            }
        }

        var user = AppUserMapper.ToEntity(dto);

        var result = await _userManager.CreateAsync(
            user, dto.Password);

        if (!result.Succeeded)
            return (result, null);

        var createdUser = await _userManager.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .FirstAsync(u => u.Id == user.Id);

        return (
            result,
            AppUserMapper.ToResponseDto(createdUser)
        );
    }

    public async Task<IdentityResult?> UpdateAsync(
        string id, UpdateAppUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return null;

        if (dto.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments
                .AnyAsync(d =>
                    d.DepartmentId == dto.DepartmentId &&
                    d.IsActive);

            if (!departmentExists)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "Selected department does not exist or is inactive."
                });
            }
        }

        AppUserMapper.UpdateEntity(user, dto);

        return await _userManager.UpdateAsync(user);
    }

    public async Task<IdentityResult?> DeactivateAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return null;

        // Soft delete: preserve Identity and ticket relationships.
        user.IsActive = false;

        return await _userManager.UpdateAsync(user);
    }
}