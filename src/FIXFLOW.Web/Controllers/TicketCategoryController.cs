using System.Net.Http.Json;
using FIXFLOW.Common.DTOs.TicketCategory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FIXFLOW.Controllers;

[Authorize(Roles = "Admin")]
public class TicketCategoryController : Controller
{
    private readonly HttpClient _httpClient;

    public TicketCategoryController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = new List<TicketCategoryResponseDto>();
        var response = await _httpClient.GetAsync("TicketCategories");

        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<List<TicketCategoryResponseDto>>();
            if (data != null)
                categories = data;
        }

        return View(categories);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTicketCategoryDto model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var response = await _httpClient.PostAsJsonAsync("TicketCategories", model);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, string.IsNullOrWhiteSpace(errorText)
                ? "Could not create ticket category."
                : errorText);
            return View(model);
        }

        TempData["Success"] = "Ticket category created successfully.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"TicketCategories/{id}");
        if (!response.IsSuccessStatusCode)
            return NotFound();

        var category = await response.Content.ReadFromJsonAsync<TicketCategoryResponseDto>();
        if (category == null)
            return NotFound();

        var model = new UpdateTicketCategoryDto
        {
            CategoryName = category.CategoryName,
            Description = category.Description,
            IsActive = category.IsActive
        };

        ViewBag.TicketCategoryId = category.TicketCategoryId;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateTicketCategoryDto model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.TicketCategoryId = id;
            return View(model);
        }

        var response = await _httpClient.PutAsJsonAsync($"TicketCategories/{id}", model);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, string.IsNullOrWhiteSpace(errorText)
                ? "Could not update ticket category."
                : errorText);
            ViewBag.TicketCategoryId = id;
            return View(model);
        }

        TempData["Success"] = "Ticket category updated successfully.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.DeleteAsync($"TicketCategories/{id}");

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not delete ticket category."
                : errorText;
        }
        else
        {
            TempData["Success"] = "Ticket category deleted successfully.";
        }

        return RedirectToAction("Index");
    }
}