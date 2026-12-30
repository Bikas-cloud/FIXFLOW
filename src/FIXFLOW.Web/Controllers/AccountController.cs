using System.Net.Http.Json;
using System.Security.Claims;
using FIXFLOW.Common.DTOs.Auth;
using FIXFLOW.Common.DTOs.Department;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FIXFLOW.Controllers;

public class AccountController : Controller
{
    private readonly HttpClient _httpClient;

    public AccountController(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7208/api/";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginDto model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var response = await _httpClient.PostAsJsonAsync("Auth/login", model);

        if (!response.IsSuccessStatusCode)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var authUser = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        if (authUser == null)
        {
            ModelState.AddModelError(string.Empty, "Login failed. Please try again.");
            return View(model);
        }

        await SignInUserAsync(authUser);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        await LoadDepartmentsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterDto model)
    {
        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model.DepartmentId);
            return View(model);
        }

        var response = await _httpClient.PostAsJsonAsync("Auth/register", model);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, string.IsNullOrWhiteSpace(errorText)
                ? "Registration failed."
                : errorText);
            await LoadDepartmentsAsync(model.DepartmentId);
            return View(model);
        }

        var authUser = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        if (authUser != null)
            await SignInUserAsync(authUser);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task SignInUserAsync(AuthResponseDto authUser)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, authUser.UserId),
            new Claim(ClaimTypes.Name, authUser.FullName),
            new Claim(ClaimTypes.Email, authUser.Email)
        };

        foreach (var role in authUser.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }

    private async Task LoadDepartmentsAsync(int? selectedDepartmentId = null)
    {
        var departments = new List<DepartmentResponseDto>();
        var response = await _httpClient.GetAsync("Departments");

        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<List<DepartmentResponseDto>>();
            if (data != null)
                departments = data.Where(d => d.IsActive).ToList();
        }

        ViewBag.Departments = new SelectList(departments, "DepartmentId", "DepartmentName", selectedDepartmentId);
    }
}