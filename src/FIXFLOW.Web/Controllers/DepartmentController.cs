using FIXFLOW.Common.DTOs.Department;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

[Authorize(Roles = "Admin")]
public class DepartmentController : Controller
{
    private readonly HttpClient _httpClient;

    public DepartmentController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var departments = new List<DepartmentResponseDto>();
        var response = await _httpClient.GetAsync("Departments");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            departments = JsonConvert.DeserializeObject<List<DepartmentResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load departments from the API.";
        }

        return View(departments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"Departments/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var department = JsonConvert.DeserializeObject<DepartmentResponseDto>(json);
        if (department == null)
        {
            return NotFound();
        }

        return View(department);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDepartmentDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("Departments", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Department created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create department: {errorBody}");
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"Departments/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var department = JsonConvert.DeserializeObject<DepartmentResponseDto>(json);
        if (department == null)
        {
            return NotFound();
        }

        var dto = new UpdateDepartmentDto
        {
            DepartmentName = department.DepartmentName,
            Description = department.Description,
            IsActive = department.IsActive
        };

        ViewBag.DepartmentId = department.DepartmentId;
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateDepartmentDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.DepartmentId = id;
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"Departments/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Department updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update department: {errorBody}");
        ViewBag.DepartmentId = id;
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.GetAsync($"Departments/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var department = JsonConvert.DeserializeObject<DepartmentResponseDto>(json);
        if (department == null)
        {
            return NotFound();
        }

        return View(department);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var response = await _httpClient.DeleteAsync($"Departments/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Department deactivated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not deactivate department: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}