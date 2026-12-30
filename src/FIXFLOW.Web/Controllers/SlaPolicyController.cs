using System.Text;
using FIXFLOW.Common.DTOs.SlaPolicy;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

[Authorize(Roles = "Admin")]
public class SlaPolicyController : Controller
{
    private readonly HttpClient _httpClient;

    public SlaPolicyController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var policies = new List<SlaPolicyResponseDto>();
        var response = await _httpClient.GetAsync("SlaPolicies");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            policies = JsonConvert.DeserializeObject<List<SlaPolicyResponseDto>>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load SLA policies from the API.";
        }

        return View(policies);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _httpClient.GetAsync($"SlaPolicies/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var policy = JsonConvert.DeserializeObject<SlaPolicyResponseDto>(json);
        if (policy == null)
        {
            return NotFound();
        }

        return View(policy);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateSlaPolicyDto { EffectiveFrom = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSlaPolicyDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("SlaPolicies", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "SLA policy created successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to create SLA policy: {errorBody}");
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _httpClient.GetAsync($"SlaPolicies/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var policy = JsonConvert.DeserializeObject<SlaPolicyResponseDto>(json);
        if (policy == null)
        {
            return NotFound();
        }

        var dto = new UpdateSlaPolicyDto
        {
            PolicyName = policy.PolicyName,
            Priority = policy.Priority,
            FirstResponseTargetMinutes = policy.FirstResponseTargetMinutes,
            ResolutionTargetMinutes = policy.ResolutionTargetMinutes,
            IsActive = policy.IsActive,
            EffectiveFrom = policy.EffectiveFrom,
            EffectiveTo = policy.EffectiveTo
        };

        ViewBag.SlaPolicyId = policy.SlaPolicyId;
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateSlaPolicyDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.SlaPolicyId = id;
            return View(dto);
        }

        var content = new StringContent(
            JsonConvert.SerializeObject(dto),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"SlaPolicies/{id}", content);
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "SLA policy updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        ModelState.AddModelError(string.Empty, $"Failed to update SLA policy: {errorBody}");
        ViewBag.SlaPolicyId = id;
        return View(dto);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _httpClient.GetAsync($"SlaPolicies/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return NotFound();
        }

        var json = await response.Content.ReadAsStringAsync();
        var policy = JsonConvert.DeserializeObject<SlaPolicyResponseDto>(json);
        if (policy == null)
        {
            return NotFound();
        }

        return View(policy);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var response = await _httpClient.DeleteAsync($"SlaPolicies/{id}");
        if (response.IsSuccessStatusCode)
        {
            TempData["Success"] = "SLA policy deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        var errorBody = await response.Content.ReadAsStringAsync();
        TempData["Error"] = $"Could not delete SLA policy: {errorBody}";
        return RedirectToAction(nameof(Index));
    }
}