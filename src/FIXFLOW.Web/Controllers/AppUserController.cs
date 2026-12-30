using System.Text;
using FIXFLOW.Common.DTOs.AppUser;
using FIXFLOW.Common.DTOs.Department;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;


namespace FIXFLOW.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AppUserController : Controller
{
    private readonly HttpClient _httpClient;

    public AppUserController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    private async Task LoadDepartmentsAsync(int? selectedDepartmentId = null, bool activeOnly = false)
    {
        var departments = new List<DepartmentResponseDto>();
        var response = await _httpClient.GetAsync("Departments");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            departments = JsonConvert.DeserializeObject<List<DepartmentResponseDto>>(json) ?? new();

            if (activeOnly)
            {
                departments = departments.Where(d => d.IsActive).ToList();
            }
        }

        ViewBag.Departments = new SelectList(
            departments,
            nameof(DepartmentResponseDto.DepartmentId),
            nameof(DepartmentResponseDto.DepartmentName),
            selectedDepartmentId);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = new List<AppUserResponseDto>();
        var response = await _httpClient.GetAsync("AppUsers");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            users = JsonConvert.DeserializeObject<List<AppUserResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load users from the API.";
        }

        return View(users);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var response = await _httpClient.GetAsync($"AppUsers/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var user = JsonConvert.DeserializeObject<AppUserResponseDto>(json);
        if (user == null)
        {
            return NotFound();
        }

        return View(user);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadDepartmentsAsync(activeOnly: true);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAppUserDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(dto.DepartmentId, activeOnly: true);
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("AppUsers", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "User created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create user: {errorBody}");
        await LoadDepartmentsAsync(dto.DepartmentId, activeOnly: true);
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var response = await _httpClient.GetAsync($"AppUsers/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var user = JsonConvert.DeserializeObject<AppUserResponseDto>(json);
        if (user == null)
        {
            return NotFound();
        }

        var dto = new UpdateAppUserDto
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive
        };

        ViewBag.UserId = user.Id;
        ViewBag.UserEmail = user.Email;
        await LoadDepartmentsAsync(user.DepartmentId);
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UpdateAppUserDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.UserId = id;
            await LoadDepartmentsAsync(dto.DepartmentId);
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"AppUsers/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "User updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update user: {errorBody}");
        ViewBag.UserId = id;
        await LoadDepartmentsAsync(dto.DepartmentId);
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Deactivate(string id)
    {
        var response = await _httpClient.GetAsync($"AppUsers/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var user = JsonConvert.DeserializeObject<AppUserResponseDto>(json);
        if (user == null)
        {
            return NotFound();
        }

        return View(user);
    }

    [HttpPost, ActionName("Deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateConfirmed(string id)
    {
        var response = await _httpClient.DeleteAsync($"AppUsers/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "User deactivated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not deactivate user: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}