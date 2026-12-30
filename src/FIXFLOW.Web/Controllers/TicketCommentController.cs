using System.Net.Http.Json;
using System.Security.Claims;
using FIXFLOW.Common.DTOs.Ticket;
using FIXFLOW.Common.DTOs.TicketComment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FIXFLOW.Controllers;

[Authorize]
public class TicketCommentController : Controller
{
    private readonly HttpClient _httpClient;

    public TicketCommentController(HttpClient httpClient, IConfiguration configuration)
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

        var comments = new List<TicketCommentResponseDto>();
        var res = await _httpClient.GetAsync($"TicketComments/ticket/{ticketId}");
        if (res.IsSuccessStatusCode)
        {
            comments = await res.Content.ReadFromJsonAsync<List<TicketCommentResponseDto>>() ?? new();
        }

        if (!User.IsInRole("Admin") && !User.IsInRole("Technician"))
            comments = comments.Where(c => !c.IsInternal).ToList();

        ViewBag.Ticket = ticket;
        return View(comments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int ticketId, string commentText, bool isInternal = false)
    {
        if (string.IsNullOrWhiteSpace(commentText))
        {
            TempData["Error"] = "Comment cannot be empty.";
            return RedirectToAction("Index", new { ticketId });
        }

        var dto = new CreateTicketCommentDto
        {
            TicketId = ticketId,
            AuthorUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            CommentText = commentText,
            IsInternal = (User.IsInRole("Admin") || User.IsInRole("Technician")) && isInternal
        };

        var response = await _httpClient.PostAsJsonAsync("TicketComments", dto);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not add comment."
                : errorText;
        }
        else
        {
            TempData["Success"] = "Comment added.";
        }

        return RedirectToAction("Index", new { ticketId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"TicketComments/{id}");
        if (!response.IsSuccessStatusCode)
            return NotFound();

        var comment = await response.Content.ReadFromJsonAsync<TicketCommentResponseDto>();
        if (comment == null)
            return NotFound();

        ViewBag.CommentId = comment.CommentId;
        ViewBag.TicketId = comment.TicketId;
        ViewBag.TicketNumber = comment.TicketNumber;

        return View(new UpdateTicketCommentDto { CommentText = comment.CommentText });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, int ticketId, UpdateTicketCommentDto model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.CommentId = id;
            ViewBag.TicketId = ticketId;
            return View(model);
        }

        var response = await _httpClient.PutAsJsonAsync($"TicketComments/{id}", model);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, string.IsNullOrWhiteSpace(errorText)
                ? "Could not update comment."
                : errorText);
            ViewBag.CommentId = id;
            ViewBag.TicketId = ticketId;
            return View(model);
        }

        TempData["Success"] = "Comment updated.";
        return RedirectToAction("Index", new { ticketId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int ticketId)
    {
        var response = await _httpClient.DeleteAsync($"TicketComments/{id}");

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(errorText)
                ? "Could not delete comment."
                : errorText;
        }
        else
        {
            TempData["Success"] = "Comment deleted.";
        }

        return RedirectToAction("Index", new { ticketId });
    }
}