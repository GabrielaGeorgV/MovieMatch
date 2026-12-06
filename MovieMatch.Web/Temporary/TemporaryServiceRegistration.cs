// ВРЕМЕННО. Регистрира временните услуги на администрацията и временното пълнене на празната база.
// В Program.cs има ЕДИН ред, който извиква този метод: builder.Services.AddTemporarySampleServices();
// Махни го заедно с папката Temporary, когато Член 3 и Член 5 качат своите услуги.
//
// Класът е в namespace Microsoft.Extensions.DependencyInjection нарочно: така Program.cs не се нуждае
// от "using MovieMatch.Web.Temporary" и временните имена не се бъркат с истинските от MovieMatch.Application.

using MovieMatch.Web.Temporary;

namespace Microsoft.Extensions.DependencyInjection;

public static class TemporaryServiceRegistration
{
    public static IServiceCollection AddTemporarySampleServices(this IServiceCollection services)
    {
        // Singleton: едно общо „хранилище“ за всички посетители, докато сайтът работи.
        services.AddSingleton<SampleStore>();

        // Scoped: по едно копие на услугата за всеки посетител, за да знае кой е влязъл.
        services.AddScoped<SampleAdminService>();
        services.AddScoped<IAdminMovieService>(sp => sp.GetRequiredService<SampleAdminService>());
        services.AddScoped<IAdminLookupService>(sp => sp.GetRequiredService<SampleAdminService>());
        services.AddScoped<IGenreService>(sp => sp.GetRequiredService<SampleAdminService>());

        services.AddScoped<IAccountService, SampleAccountService>();
        services.AddScoped<IImportService, SampleImportService>();

        // При стартиране пълни ПРАЗНАТА база с примерни филми (само в Development).
        services.AddHostedService<SampleDatabaseSeeder>();

        return services;
    }
}
