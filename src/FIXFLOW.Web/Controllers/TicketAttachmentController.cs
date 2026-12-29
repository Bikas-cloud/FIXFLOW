using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using FIXFLOW.Common.DTOs.Ticket;
using FIXFLOW.Common.DTOs.TicketAttachment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FIXFLOW.Controllers;

[Authorize]
public class TicketAttachmentController : Controller
{
    private readonly HttpClient _httpClient;

    public TicketAttachmentController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index(int ticketId)
    {
        var ticketRes = await _httpClient.GetAsync($"Tickets/{ticketId}");
        if (!ticketRes.IsSuccessStatusCode)
            return NotFound();

        var ticket = await ticketRes.Content.ReadFromJsonAsync<TicketResponseDto>();
        if (ticket == null)
            return NotFound();

        var attachments = new List<TicketAttachmentResponseDto>();
        var res = await _httpClient.GetAsync($"TicketAttachments/ticket/{ticketId}");
        if (res.IsSuccessStatusCode)
        {
            attachments = await res.Content.ReadFromJsonAsync<List<TicketAttachmentResponseDto>>() ?? new();
        }

        ViewBag.Ticket = ticket;
        return View(attachments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(int ticketId, IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please select a file to upload.";
            return RedirectToAction("Index", new { ticketId });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(ticketId.ToString()), "TicketId");
        form.Add(new StringContent(userId), "UploadedByUserId");

        await using var stream = file.OpenReadStream();
        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
        form.Add(fileContent, "File", file.FileName);

        var response = await _httpClient.PostAsync("TicketAttachments", form);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not upload file."
                : errorText;
        }
        else
        {
            TempData["Success"] = "File uploaded successfully.";
        }

        return RedirectToAction("Index", new { ticketId });
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id)
    {
        var response = await _httpClient.GetAsync($"TicketAttachments/{id}/download");
        if (!response.IsSuccessStatusCode)
            return NotFound();

        var bytes = await response.Content.ReadAsByteArrayAsync();
        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"attachment-{id}";

        return File(bytes, contentType, fileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int ticketId)
    {
        var response = await _httpClient.DeleteAsync($"TicketAttachments/{id}");

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not delete file."
                : errorText;
        }
        else
        {
            TempData["Success"] = "File deleted successfully.";
        }

        return RedirectToAction("Index", new { ticketId });
    }
}