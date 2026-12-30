using System.Net.Http.Json;
using System.Security.Claims;
using FIXFLOW.Common.DTOs.Technician;
using FIXFLOW.Common.DTOs.Ticket;
using FIXFLOW.Common.DTOs.TicketAssignment;
using FIXFLOW.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FIXFLOW.Controllers;

[Authorize(Roles = "Admin,Technician")]
public class TicketAssignmentController : Controller
{
    private readonly HttpClient _httpClient;

    public TicketAssignmentController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var assignments = new List<TicketAssignmentResponseDto>();
        var response = await _httpClient.GetAsync("TicketAssignments");

        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<List<TicketAssignmentResponseDto>>();
            if (data != null)
                assignments = data;
        }

        return View(assignments);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? ticketId = null)
    {
        await LoadDropdownsAsync(ticketId);
        return View(new CreateTicketAssignmentDto { TicketId = ticketId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTicketAssignmentDto model)
    {
        model.AssignedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        ModelState.Remove(nameof(model.AssignedByUserId));

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model.TicketId, model.TechnicianId);
            return View(model);
        }

        var response = await _httpClient.PostAsJsonAsync("TicketAssignments", model);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, string.IsNullOrWhiteSpace(errorText)
                ? "Could not assign technician."
                : errorText);
            await LoadDropdownsAsync(model.TicketId, model.TechnicianId);
            return View(model);
        }

        TempData["Success"] = "Technician assigned successfully.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unassign(int id)
    {
        var response = await _httpClient.DeleteAsync($"TicketAssignments/{id}");

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not unassign technician."
                : errorText;
        }
        else
        {
            TempData["Success"] = "Technician unassigned successfully.";
        }

        return RedirectToAction("Index");
    }

    private async Task LoadDropdownsAsync(int? selectedTicketId = null, int? selectedTechnicianId = null)
    {
        var tickets = new List<TicketResponseDto>();
        var ticketRes = await _httpClient.GetAsync("Tickets");
        if (ticketRes.IsSuccessStatusCode)
        {
            tickets = (await ticketRes.Content.ReadFromJsonAsync<List<TicketResponseDto>>())?
                .Where(t => t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed)
                .ToList() ?? new();
        }

        var technicians = new List<TechnicianResponseDto>();
        var techRes = await _httpClient.GetAsync("Technicians");
        if (techRes.IsSuccessStatusCode)
        {
            technicians = (await techRes.Content.ReadFromJsonAsync<List<TechnicianResponseDto>>())?
                .Where(t => t.AvailabilityStatus != TechnicianAvailabilityStatus.Unavailable)
                .ToList() ?? new();
        }

        ViewBag.Tickets = new SelectList(tickets, "TicketId", "TicketNumber", selectedTicketId);
        ViewBag.Technicians = new SelectList(technicians, "TechnicianId", "FullName", selectedTechnicianId);
    }
}