using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using time_banking.Data;
using time_banking.Models;
using time_banking.Options;
using time_banking.Pages.Account;
using time_banking.Pages.Requests;
using time_banking.Services;
using time_banking.Validation;
using time_banking.Validation.Admin;
using time_banking.Validation.Account;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<CloudinaryOptions>(
    builder.Configuration.GetSection(CloudinaryOptions.SectionName));

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;

        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
});

builder.Services.AddAuthentication()
    .AddGoogle(options =>
    {
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"] ?? "";
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? "";
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdminRole", policy => policy.RequireRole("Admin"));
});

// đăng ký fluentvalidation
builder.Services.AddScoped<IValidator<RegisterModel.InputModel>, RegisterInputValidator>();
builder.Services.AddScoped<IValidator<LoginModel.InputModel>, LoginInputValidator>();
builder.Services.AddScoped<IValidator<CreateModel.InputModel>, CreateRequestInputValidator>();
builder.Services.AddScoped<IValidator<RateModel.InputModel>, RateRequestInputValidator>();
builder.Services.AddScoped<IValidator<time_banking.Pages.Admin.Users.CreateModel.InputModel>, CreateUserInputValidator>();
builder.Services.AddScoped<IValidator<ProfileModel.EditProfileInput>, EditProfileInputValidator>();
builder.Services.AddScoped<IValidator<time_banking.Pages.Admin.Categories.CreateModel.InputModel>, CreateCategoryInputValidator>();
builder.Services.AddScoped<IValidator<time_banking.Pages.Admin.Categories.EditModel.InputModel>, EditCategoryInputValidator>();
builder.Services.AddScoped<IValidator<time_banking.Pages.Admin.Users.IndexModel.BalanceAdjustmentInput>, BalanceAdjustmentInputValidator>();

// đăng ký service
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddScoped<IRequestService, RequestService>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAvatarStorageService, CloudinaryAvatarStorageService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", "RequireAdminRole");
})
.AddMvcOptions(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        await context.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var roleName in new[] { "Admin", "Member" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred during database migration or seed.");
        throw;
    }
}

app.UseStatusCodePagesWithReExecute("/Status", "?code={0}");

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<time_banking.Helpers.BanCheckMiddleware>();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
