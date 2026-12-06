using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Application.Interfaces;
using MovieMatch.Application.Lists;
using MovieMatch.Application.Lookups;
using MovieMatch.Application.Movies;
using MovieMatch.Application.Preferences;
using MovieMatch.Application.Ratings;
using MovieMatch.Application.Recommendations;
using MovieMatch.Application.Reviews;
using MovieMatch.Data;
using MovieMatch.Data.Identity;
using MovieMatch.Data.Sessions;
using MovieMatch.Web.Components;
using MovieMatch.Web.Components.Account;
using MovieMatch.Web.Services;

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

// Database.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IDataSessionFactory, EfDataSessionFactory>();
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<ICurrentUser, BlazorCurrentUser>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IListService, ListService>();
builder.Services.AddScoped<IPreferenceService, PreferenceService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<
    IEmailSender<ApplicationUser>,
    IdentityNoOpEmailSender>();

// ВРЕМЕННО (Член 2): администрацията с примерни данни и пълнене на празната база с примерни филми.
// Махни този ред заедно с папката MovieMatch.Web/Temporary, когато Член 3 и Член 5 качат своите услуги.
builder.Services.AddTemporarySampleServices();

var app = builder.Build();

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
