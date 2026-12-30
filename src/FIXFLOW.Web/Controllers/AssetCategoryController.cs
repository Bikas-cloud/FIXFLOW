using System.Text;
using FIXFLOW.Common.DTOs.AssetCategory;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AssetCategoryController : Controller
{
    private readonly HttpClient _httpClient;

    public AssetCategoryController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = new List<AssetCategoryResponseDto>();
        var response = await _httpClient.GetAsync("AssetCategories");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            categories = JsonConvert.DeserializeObject<List<AssetCategoryResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load asset categories from the API.";
        }

        return View(categories);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"AssetCategories/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var category = JsonConvert.DeserializeObject<AssetCategoryResponseDto>(json);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAssetCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("AssetCategories", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Asset category created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create asset category: {errorBody}");
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"AssetCategories/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var category = JsonConvert.DeserializeObject<AssetCategoryResponseDto>(json);
        if (category == null)
        {
            return NotFound();
        }

        var dto = new UpdateAssetCategoryDto
        {
            CategoryName = category.CategoryName,
            Description = category.Description,
            IsActive = category.IsActive
        };

        ViewBag.AssetCategoryId = category.AssetCategoryId;
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateAssetCategoryDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AssetCategoryId = id;
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"AssetCategories/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Asset category updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update asset category: {errorBody}");
        ViewBag.AssetCategoryId = id;
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.GetAsync($"AssetCategories/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var category = JsonConvert.DeserializeObject<AssetCategoryResponseDto>(json);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var response = await _httpClient.DeleteAsync($"AssetCategories/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Asset category updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not delete asset category: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}