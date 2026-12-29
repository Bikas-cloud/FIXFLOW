using FIXFLOW.BLL.Interfaces;
using FIXFLOW.BLL.Services;
using FIXFLOW.DAL.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDataProtection();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services
    .AddIdentityCore<FIXFLOW.DAL.Entities.AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddRoles<Microsoft.AspNetCore.Identity.IdentityRole>() 
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddScoped<ITechnicianService, TechnicianService>();
builder.Services.AddScoped<IAppUserService, AppUserService>();
// Add services to the container.
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<ISlaPolicyService, SlaPolicyService>();
builder.Services.AddControllers();
builder.Services.AddScoped<ITicketAttachmentService,TicketAttachmentService>();
builder.Services.AddScoped<
    ITicketCategoryService,
    TicketCategoryService>();
builder.Services.AddScoped<
    ITicketStatusHistoryService,
    TicketStatusHistoryService>();
builder.Services.AddScoped<ITicketCommentService, TicketCommentService>();
builder.Services.AddScoped<FIXFLOW.BLL.Interfaces.IFileStorageService,FIXFLOW.Api.Infrastructure.LocalFileStorageService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<ITicketAssignmentService,TicketAssignmentService>();
builder.Services.AddScoped<IAssetMaintenanceRecordService, AssetMaintenanceRecordService>();
builder.Services.AddScoped<IAssetService, AssetService>();
builder.Services.AddScoped<IAssetCategoryService, AssetCategoryService>();
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<FIXFLOW.DAL.Entities.AppUser>>();

    string[] roles = ["Admin", "Technician", "Requester"];
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    const string adminEmail = "admin@fixflow.local";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        adminUser = new FIXFLOW.DAL.Entities.AppUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "System Admin",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(adminUser, "Admin@123");
        if (createResult.Succeeded)
            await userManager.AddToRoleAsync(adminUser, "Admin");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
