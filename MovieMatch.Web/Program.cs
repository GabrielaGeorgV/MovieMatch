using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Application.Genres;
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
using MovieMatch.Web.Data;
using MovieMatch.Web.Services;
using MovieMatch.Data.Seed;
using System.Net.Http.Headers;
using MovieMatch.Application.Import;
using MovieMatch.Application.Import.Tmdb;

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

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;

    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();

// Member 5: authorization and account services.
builder.Services.AddScoped<IAccessGuard, AccessGuard>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<CurrentUserDisplayNameService>();

// Database.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Application services.
builder.Services.AddScoped<IDataSessionFactory, EfDataSessionFactory>();
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IAdminMovieEditService, AdminMovieEditService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<ICurrentUser, BlazorCurrentUser>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IListService, ListService>();
builder.Services.AddScoped<IPreferenceService, PreferenceService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
// Член 3: импорт на филми от TMDB.
var tmdbToken = builder.Configuration["Tmdb:ReadAccessToken"];

if (string.IsNullOrWhiteSpace(tmdbToken) && builder.Environment.IsDevelopment())
{
    // Няма ключ (например при колегите) → примерни филми без интернет.
    builder.Services.AddSingleton<ITmdbClient, FakeTmdbClient>();
}
else
{
    builder.Services.AddHttpClient<ITmdbClient, TmdbClient>(client =>
    {
        client.BaseAddress = new Uri("https://api.themoviedb.org/3/");
        client.Timeout = TimeSpan.FromSeconds(10);

        if (!string.IsNullOrWhiteSpace(tmdbToken))
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", tmdbToken);
        }
    });
}

builder.Services.AddScoped<IImportService, ImportService>();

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
    options.Password.RequiredUniqueChars = 1;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddPasswordValidator<LetterAndDigitPasswordValidator>()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<
    IEmailSender<ApplicationUser>,
    IdentityNoOpEmailSender>();

// ВРЕМЕННО (Член 2): администрацията с примерни данни и пълнене на празната база с примерни филми.
// Махни този ред заедно с папката MovieMatch.Web/Temporary, когато Член 3 и Член 5 качат своите услуги.
builder.Services.AddTemporarySampleServices();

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

    await CatalogSeeder.SeedAsync(
        services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>());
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
