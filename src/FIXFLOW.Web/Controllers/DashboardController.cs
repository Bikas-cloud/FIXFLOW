using FIXFLOW.Common.DTOs.Dashboard;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;

namespace FIXFLOW.Web.Controllers;

public class DashboardController : Controller
{
    private readonly HttpClient _httpClient;

    public DashboardController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var summary = new DashboardSummaryDto();
        var response = await _httpClient.GetAsync("Dashboard/summary");

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            summary = JsonConvert.DeserializeObject<DashboardSummaryDto>(json) ?? new();
        }
        else
        {
            TempData["Error"] = "Could not load dashboard summary from the API.";
        }

        return View(summary);
    }
}