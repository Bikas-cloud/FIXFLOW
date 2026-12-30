using System.Text;
using FIXFLOW.Common.DTOs.Location;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

[Authorize(Roles = "Admin")]
public class LocationController : Controller
{
    private readonly HttpClient _httpClient;

    public LocationController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var locations = new List<LocationResponseDto>();
        var response = await _httpClient.GetAsync("Locations");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            locations = JsonConvert.DeserializeObject<List<LocationResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load locations from the API.";
        }

        return View(locations);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"Locations/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var location = JsonConvert.DeserializeObject<LocationResponseDto>(json);
        if (location == null)
        {
            return NotFound();
        }

        return View(location);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateLocationDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("Locations", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Location created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create location: {errorBody}");
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"Locations/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var location = JsonConvert.DeserializeObject<LocationResponseDto>(json);
        if (location == null)
        {
            return NotFound();
        }

        var dto = new UpdateLocationDto
        {
            BuildingName = location.BuildingName,
            FloorNumber = location.FloorNumber,
            RoomNumber = location.RoomNumber,
            Description = location.Description
        };

        ViewBag.LocationId = location.LocationId;
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateLocationDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.LocationId = id;
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"Locations/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Location updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update location: {errorBody}");
        ViewBag.LocationId = id;
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.GetAsync($"Locations/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var location = JsonConvert.DeserializeObject<LocationResponseDto>(json);
        if (location == null)
        {
            return NotFound();
        }

        return View(location);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var response = await _httpClient.DeleteAsync($"Locations/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Location deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not delete location: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}