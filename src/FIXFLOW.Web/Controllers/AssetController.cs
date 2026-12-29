using System.Text;
using FIXFLOW.Common.DTOs.Asset;
using FIXFLOW.Common.DTOs.AssetCategory;
using FIXFLOW.Common.DTOs.Location;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

public class AssetController : Controller
{
    private readonly HttpClient _httpClient;

    public AssetController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    private async Task LoadDropdownsAsync(int? selectedCategoryId = null, int? selectedLocationId = null, bool activeCategoriesOnly = false)
    {
        var categories = new List<AssetCategoryResponseDto>();
        var catResponse = await _httpClient.GetAsync("AssetCategories");
        if (catResponse.IsSuccessStatusCode)
        {
            var json = await catResponse.Content.ReadAsStringAsync();
            categories = JsonConvert.DeserializeObject<List<AssetCategoryResponseDto>>(json) ?? new();
            if (activeCategoriesOnly)
            {
                categories = categories.Where(c => c.IsActive).ToList();
            }
        }

        ViewBag.AssetCategories = new SelectList(
            categories,
            nameof(AssetCategoryResponseDto.AssetCategoryId),
            nameof(AssetCategoryResponseDto.CategoryName),
            selectedCategoryId);

        var locations = new List<LocationResponseDto>();
        var locResponse = await _httpClient.GetAsync("Locations");
        if (locResponse.IsSuccessStatusCode)
        {
            var json = await locResponse.Content.ReadAsStringAsync();
            locations = JsonConvert.DeserializeObject<List<LocationResponseDto>>(json) ?? new();
        }

        var locationItems = locations.Select(l => new
        {
            l.LocationId,
            DisplayName = string.Join(" - ", new[] { l.BuildingName, l.FloorNumber, l.RoomNumber }.Where(s => !string.IsNullOrWhiteSpace(s)))
        }).ToList();

        ViewBag.Locations = new SelectList(locationItems, "LocationId", "DisplayName", selectedLocationId);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var assets = new List<AssetResponseDto>();
        var response = await _httpClient.GetAsync("Assets");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            assets = JsonConvert.DeserializeObject<List<AssetResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load assets from the API.";
        }

        return View(assets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"Assets/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var asset = JsonConvert.DeserializeObject<AssetResponseDto>(json);
        if (asset == null)
        {
            return NotFound();
        }

        return View(asset);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync(activeCategoriesOnly: true);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAssetDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(dto.AssetCategoryId, dto.LocationId, activeCategoriesOnly: true);
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("Assets", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Asset created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create asset: {errorBody}");
        await LoadDropdownsAsync(dto.AssetCategoryId, dto.LocationId, activeCategoriesOnly: true);
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"Assets/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var asset = JsonConvert.DeserializeObject<AssetResponseDto>(json);
        if (asset == null)
        {
            return NotFound();
        }

        var dto = new UpdateAssetDto
        {
            AssetTag = asset.AssetTag,
            AssetName = asset.AssetName,
            AssetCategoryId = asset.AssetCategoryId,
            Manufacturer = asset.Manufacturer,
            ModelNumber = asset.ModelNumber,
            SerialNumber = asset.SerialNumber,
            PurchaseDate = asset.PurchaseDate,
            WarrantyExpiryDate = asset.WarrantyExpiryDate,
            LocationId = asset.LocationId,
            Condition = asset.Condition,
            IsActive = asset.IsActive,
            Notes = asset.Notes
        };

        ViewBag.AssetId = asset.AssetId;
        await LoadDropdownsAsync(asset.AssetCategoryId, asset.LocationId);
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateAssetDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AssetId = id;
            await LoadDropdownsAsync(dto.AssetCategoryId, dto.LocationId);
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"Assets/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Asset updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update asset: {errorBody}");
        ViewBag.AssetId = id;
        await LoadDropdownsAsync(dto.AssetCategoryId, dto.LocationId);
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.GetAsync($"Assets/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var asset = JsonConvert.DeserializeObject<AssetResponseDto>(json);
        if (asset == null)
        {
            return NotFound();
        }

        return View(asset);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var response = await _httpClient.DeleteAsync($"Assets/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Asset deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not delete asset: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}