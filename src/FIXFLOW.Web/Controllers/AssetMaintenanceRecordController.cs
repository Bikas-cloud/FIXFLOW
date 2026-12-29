using System.Text;
using FIXFLOW.Common.DTOs.Asset;
using FIXFLOW.Common.DTOs.AssetMaintenanceRecord;
using FIXFLOW.Common.DTOs.Technician;
using FIXFLOW.Common.DTOs.Ticket;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

public class AssetMaintenanceRecordController : Controller
{
    private readonly HttpClient _httpClient;

    public AssetMaintenanceRecordController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    private async Task LoadDropdownsAsync(
        int? selectedAssetId = null,
        int? selectedTechnicianId = null,
        int? selectedTicketId = null)
    {
        var assets = new List<AssetResponseDto>();
        var assetResponse = await _httpClient.GetAsync("Assets");
        if (assetResponse.IsSuccessStatusCode)
        {
            var json = await assetResponse.Content.ReadAsStringAsync();
            assets = JsonConvert.DeserializeObject<List<AssetResponseDto>>(json) ?? new();
        }

        ViewBag.Assets = new SelectList(
            assets.Select(a => new { a.AssetId, DisplayName = $"{a.AssetTag} - {a.AssetName}" }).ToList(),
            "AssetId",
            "DisplayName",
            selectedAssetId);

        var technicians = new List<TechnicianResponseDto>();
        var techResponse = await _httpClient.GetAsync("Technicians");
        if (techResponse.IsSuccessStatusCode)
        {
            var json = await techResponse.Content.ReadAsStringAsync();
            technicians = JsonConvert.DeserializeObject<List<TechnicianResponseDto>>(json) ?? new();
        }

        ViewBag.Technicians = new SelectList(
            technicians.Select(t => new { t.TechnicianId, DisplayName = $"{t.EmployeeCode} - {t.FullName}" }).ToList(),
            "TechnicianId",
            "DisplayName",
            selectedTechnicianId);

        var tickets = new List<TicketResponseDto>();
        var ticketResponse = await _httpClient.GetAsync("Tickets");
        if (ticketResponse.IsSuccessStatusCode)
        {
            var json = await ticketResponse.Content.ReadAsStringAsync();
            tickets = JsonConvert.DeserializeObject<List<TicketResponseDto>>(json) ?? new();
        }

        ViewBag.Tickets = new SelectList(
            tickets.Select(t => new { t.TicketId, DisplayName = $"{t.TicketNumber} - {t.Title}" }).ToList(),
            "TicketId",
            "DisplayName",
            selectedTicketId);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var records = new List<AssetMaintenanceRecordResponseDto>();
        var response = await _httpClient.GetAsync("AssetMaintenanceRecords");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            records = JsonConvert.DeserializeObject<List<AssetMaintenanceRecordResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load maintenance records from the API.";
        }

        return View(records);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"AssetMaintenanceRecords/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var record = JsonConvert.DeserializeObject<AssetMaintenanceRecordResponseDto>(json);
        if (record == null)
        {
            return NotFound();
        }

        return View(record);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        return View(new CreateAssetMaintenanceRecordDto { MaintenanceDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAssetMaintenanceRecordDto dto)
    {
        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(dto.AssetId, dto.PerformedByTechnicianId, dto.RelatedTicketId);
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("AssetMaintenanceRecords", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Maintenance record created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create maintenance record: {errorBody}");
        await LoadDropdownsAsync(dto.AssetId, dto.PerformedByTechnicianId, dto.RelatedTicketId);
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"AssetMaintenanceRecords/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var record = JsonConvert.DeserializeObject<AssetMaintenanceRecordResponseDto>(json);
        if (record == null)
        {
            return NotFound();
        }

        var dto = new UpdateAssetMaintenanceRecordDto
        {
            AssetId = record.AssetId,
            RelatedTicketId = record.RelatedTicketId,
            PerformedByTechnicianId = record.PerformedByTechnicianId,
            MaintenanceType = record.MaintenanceType,
            Description = record.Description,
            MaintenanceDate = record.MaintenanceDate,
            Outcome = record.Outcome,
            Cost = record.Cost
        };

        ViewBag.MaintenanceRecordId = record.MaintenanceRecordId;
        await LoadDropdownsAsync(record.AssetId, record.PerformedByTechnicianId, record.RelatedTicketId);
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateAssetMaintenanceRecordDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.MaintenanceRecordId = id;
            await LoadDropdownsAsync(dto.AssetId, dto.PerformedByTechnicianId, dto.RelatedTicketId);
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"AssetMaintenanceRecords/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Maintenance record updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update maintenance record: {errorBody}");
        ViewBag.MaintenanceRecordId = id;
        await LoadDropdownsAsync(dto.AssetId, dto.PerformedByTechnicianId, dto.RelatedTicketId);
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.GetAsync($"AssetMaintenanceRecords/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var record = JsonConvert.DeserializeObject<AssetMaintenanceRecordResponseDto>(json);
        if (record == null)
        {
            return NotFound();
        }

        return View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var response = await _httpClient.DeleteAsync($"AssetMaintenanceRecords/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "Maintenance record deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not delete maintenance record: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}