
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Data;
using MovieMatch.Data.Identity;
using MovieMatch.Web.Components;
using MovieMatch.Web.Components.Account;
using MovieMatch.Web.Data;
using MovieMatch.Application.Interfaces;
using MovieMatch.Web.Services;
using ApplicationUser = MovieMatch.Data.Identity.ApplicationUser;

var builder = WebApplication.CreateBuilder(args);

// Blazor.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Authentication state.
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();

builder.Services.AddScoped<
    AuthenticationStateProvider,
    IdentityRevalidatingAuthenticationStateProvider>();

// Authentication and authorization.
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})
    .AddIdentityCookies();

builder.Services.AddAuthorization();

// Application services.
builder.Services.AddScoped<IAccessGuard, AccessGuard>();
builder.Services.AddScoped<IAccountService, AccountService>();

// Database.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

//builder.Services.AddDbContextFactory<MovieMatchDbContext>(options =>
//    options.UseSqlServer(connectionString));
builder.Services.AddDbContextFactory<MovieMatchDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sql => sql.MigrationsHistoryTable(
            "__EFMigrationsHistory_MovieMatch")));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<MovieMatchDbContext>()
    .AddSignInManager()
    .AddPasswordValidator<LetterAndDigitPasswordValidator>()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<
    IEmailSender<ApplicationUser>,
    IdentityNoOpEmailSender>();

var app = builder.Build();

// Seed roles and initial admin account.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services
        .GetRequiredService<RoleManager<IdentityRole>>();

    var userManager = services
        .GetRequiredService<UserManager<ApplicationUser>>();

    await IdentitySeeder.SeedAsync(
        roleManager,
        userManager,
        builder.Configuration);
}

// Error handling.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

app.Run();
