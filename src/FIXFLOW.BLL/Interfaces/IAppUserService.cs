using FIXFLOW.Common.DTOs.AppUser;
using Microsoft.AspNetCore.Identity;

namespace FIXFLOW.BLL.Interfaces;

public interface IAppUserService
{
    Task<IEnumerable<AppUserResponseDto>> GetAllAsync();

    Task<AppUserResponseDto?> GetByIdAsync(string id);
    Task<AppUserResponseDto?> GetByNameAsync(string name);
    Task<(IdentityResult Result, AppUserResponseDto? User)>
        CreateAsync(CreateAppUserDto dto);

    Task<IdentityResult?> UpdateAsync(
        string id, UpdateAppUserDto dto);

    Task<IdentityResult?> DeactivateAsync(string id);
}