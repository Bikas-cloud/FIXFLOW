using System.Text;
using FIXFLOW.Common.DTOs.AppUser;
using FIXFLOW.Common.DTOs.Technician;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

[Authorize(Roles = "Admin")]
public class TechnicianController : Controller
{
    private readonly HttpClient _httpClient;

    public TechnicianController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    private async Task LoadUsersAsync(string? selectedUserId = null)
    {
        var users = new List<AppUserResponseDto>();
        var response = await _httpClient.GetAsync("AppUsers");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            users = (JsonConvert.DeserializeObject<List<AppUserResponseDto>>(json) ?? new())
                .Where(u => u.IsActive)
                .ToList();
        }

        var items = users.Select(u => new
        {
            u.Id,
            DisplayName = $"{u.FullName} ({u.Email})"
        }).ToList();

        ViewBag.Users = new SelectList(items, "Id", "DisplayName", selectedUserId);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var technicians = new List<TechnicianResponseDto>();
        var response = await _httpClient.GetAsync("Technicians");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            technicians = JsonConvert.DeserializeObject<List<TechnicianResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load technicians from the API.";
        }

        return View(technicians);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"Technicians/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var technician = JsonConvert.DeserializeObject<TechnicianResponseDto>(json);
        if (technician == null)
        {
            return NotFound();
        }

        return View(technician);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadUsersAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTechnicianDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadUsersAsync(dto.UserId);
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("Technicians", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Technician created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create technician: {errorBody}");
        await LoadUsersAsync(dto.UserId);
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"Technicians/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var technician = JsonConvert.DeserializeObject<TechnicianResponseDto>(json);
        if (technician == null)
        {
            return NotFound();
        }

        var dto = new UpdateTechnicianDto
        {
            EmployeeCode = technician.EmployeeCode,
            Specialization = technician.Specialization,
            AvailabilityStatus = technician.AvailabilityStatus
        };

        ViewBag.TechnicianId = technician.TechnicianId;
        ViewBag.TechnicianName = $"{technician.FullName} ({technician.Email})";
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateTechnicianDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.TechnicianId = id;
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"Technicians/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Technician updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update technician: {errorBody}");
        ViewBag.TechnicianId = id;
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.GetAsync($"Technicians/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var technician = JsonConvert.DeserializeObject<TechnicianResponseDto>(json);
        if (technician == null)
        {
            return NotFound();
        }

        return View(technician);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var response = await _httpClient.DeleteAsync($"Technicians/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Technician deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not delete technician: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}