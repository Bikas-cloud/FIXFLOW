using System.Net.Http.Json;
using System.Security.Claims;
using FIXFLOW.Common.DTOs.Asset;
using FIXFLOW.Common.DTOs.Location;
using FIXFLOW.Common.DTOs.SlaPolicy;
using FIXFLOW.Common.DTOs.Ticket;
using FIXFLOW.Common.DTOs.TicketCategory;
using FIXFLOW.Common.DTOs.TicketStatusHistory;
using FIXFLOW.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FIXFLOW.Controllers;

[Authorize]
public class TicketController : Controller
{
    private readonly HttpClient _httpClient;

    public TicketController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool overdueOnly = false)
    {
        var tickets = new List<TicketResponseDto>();
        var endpoint = overdueOnly ? "Tickets/overdue" : "Tickets";
        var response = await _httpClient.GetAsync(endpoint);

        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<List<TicketResponseDto>>();
            if (data != null)
                tickets = data;
        }

        ViewBag.OverdueOnly = overdueOnly;
        return View(tickets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"Tickets/{id}");
        if (!response.IsSuccessStatusCode)
            return NotFound();

        var ticket = await response.Content.ReadFromJsonAsync<TicketResponseDto>();
        if (ticket == null)
            return NotFound();

        var histories = new List<TicketStatusHistoryResponseDto>();
        var historyResponse = await _httpClient.GetAsync($"TicketStatusHistories/ticket/{id}");
        if (historyResponse.IsSuccessStatusCode)
        {
            var historyData = await historyResponse.Content.ReadFromJsonAsync<List<TicketStatusHistoryResponseDto>>();
            if (historyData != null)
                histories = historyData;
        }

        ViewBag.StatusHistories = histories;
        ViewBag.Statuses = new SelectList(Enum.GetValues<TicketStatus>(), ticket.Status);
        return View(ticket);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTicketDto model)
    {
        model.RequesterUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        ModelState.Remove(nameof(model.RequesterUserId));

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.TicketCategoryId, model.AssetId, model.LocationId, model.SlaPolicyId);
            return View(model);
        }

        var response = await _httpClient.PostAsJsonAsync("Tickets", model);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, string.IsNullOrWhiteSpace(errorText)
                ? "Could not create ticket."
                : errorText);
            await LoadDropdownsAsync(model.TicketCategoryId, model.AssetId, model.LocationId, model.SlaPolicyId);
            return View(model);
        }

        TempData["Success"] = "Ticket created successfully.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"Tickets/{id}");
        if (!response.IsSuccessStatusCode)
            return NotFound();

        var ticket = await response.Content.ReadFromJsonAsync<TicketResponseDto>();
        if (ticket == null)
            return NotFound();

        var model = new UpdateTicketDto
        {
            Title = ticket.Title,
            Description = ticket.Description,
            TicketCategoryId = ticket.TicketCategoryId,
            AssetId = ticket.AssetId,
            LocationId = ticket.LocationId
        };

        ViewBag.TicketId = ticket.TicketId;
        ViewBag.TicketNumber = ticket.TicketNumber;
        await LoadDropdownsAsync(model.TicketCategoryId, model.AssetId, model.LocationId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateTicketDto model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.TicketId = id;
            await LoadDropdownsAsync(model.TicketCategoryId, model.AssetId, model.LocationId);
            return View(model);
        }

        var response = await _httpClient.PutAsJsonAsync($"Tickets/{id}", model);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, string.IsNullOrWhiteSpace(errorText)
                ? "Could not update ticket."
                : errorText);
            ViewBag.TicketId = id;
            await LoadDropdownsAsync(model.TicketCategoryId, model.AssetId, model.LocationId);
            return View(model);
        }

        TempData["Success"] = "Ticket updated successfully.";
        return RedirectToAction("Details", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatus newStatus, string? changeNote)
    {
        var dto = new UpdateTicketStatusDto
        {
            NewStatus = newStatus,
            ChangedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            ChangeNote = changeNote
        };

        var response = await _httpClient.PatchAsJsonAsync($"Tickets/{id}/status", dto);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not change ticket status."
                : errorText;
        }
        else
        {
            TempData["Success"] = "Ticket status updated successfully.";
        }

        return RedirectToAction("Details", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.DeleteAsync($"Tickets/{id}");

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not delete ticket."
                : errorText;
        }
        else
        {
            TempData["Success"] = "Ticket deleted successfully.";
        }

        return RedirectToAction("Index");
    }

    private async Task LoadDropdownsAsync(
        int? selectedCategoryId = null,
        int? selectedAssetId = null,
        int? selectedLocationId = null,
        int? selectedSlaPolicyId = null)
    {
        var categories = new List<TicketCategoryResponseDto>();
        var catRes = await _httpClient.GetAsync("TicketCategories");
        if (catRes.IsSuccessStatusCode)
            categories = (await catRes.Content.ReadFromJsonAsync<List<TicketCategoryResponseDto>>())?
                .Where(c => c.IsActive).ToList() ?? new();

        var assets = new List<AssetResponseDto>();
        var assetRes = await _httpClient.GetAsync("Assets");
        if (assetRes.IsSuccessStatusCode)
            assets = (await assetRes.Content.ReadFromJsonAsync<List<AssetResponseDto>>())?
                .Where(a => a.IsActive).ToList() ?? new();

        var locations = new List<LocationResponseDto>();
        var locRes = await _httpClient.GetAsync("Locations");
        if (locRes.IsSuccessStatusCode)
            locations = await locRes.Content.ReadFromJsonAsync<List<LocationResponseDto>>() ?? new();

        var slaPolicies = new List<SlaPolicyResponseDto>();
        var slaRes = await _httpClient.GetAsync("SlaPolicies");
        if (slaRes.IsSuccessStatusCode)
            slaPolicies = (await slaRes.Content.ReadFromJsonAsync<List<SlaPolicyResponseDto>>())?
                .Where(s => s.IsActive).ToList() ?? new();

        ViewBag.TicketCategories = new SelectList(categories, "TicketCategoryId", "CategoryName", selectedCategoryId);
        ViewBag.Assets = new SelectList(assets, "AssetId", "AssetName", selectedAssetId);
        ViewBag.Locations = new SelectList(locations, "LocationId", "BuildingName", selectedLocationId);
        ViewBag.SlaPolicies = new SelectList(slaPolicies, "SlaPolicyId", "PolicyName", selectedSlaPolicyId);
    }
}