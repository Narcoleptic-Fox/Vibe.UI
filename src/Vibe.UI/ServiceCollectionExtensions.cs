using Microsoft.Extensions.DependencyInjection;
using Vibe.UI.Configuration;
using Vibe.UI.Services.Dialog;
using Vibe.UI.Services.Theme;
using Vibe.UI.Services.Toast;

namespace Vibe.UI
{
    /// <summary>
    /// Extension methods for registering Vibe.UI services with dependency injection.
    /// </summary>
    public static class ServiceCollectionExtensions
    {


        /// <summary>
        /// Adds Vibe.UI services with theme configuration to the service collection.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configureTheme">Action to configure theme options.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddVibeUI(this IServiceCollection services, Action<VibeThemeOptions>? configureTheme = null)
        {
            // Configure theme options
            VibeThemeOptions themeOptions = new();
            if (configureTheme is not null)
                configureTheme(themeOptions);

            // Register theme options and service
            services.AddSingleton(themeOptions);
            services.AddSingleton<IThemeService, ThemeService>();

            // One of each for each user. They hold what is on that user's screen, and tell that
            // user's hosts to show it. In WebAssembly a scope is the whole app, which has one
            // user. On the server a scope is one user's circuit, and a singleton there is shared
            // by everyone: what one user opened was shown to all.
            services.AddScoped<IToastService, ToastService>();
            services.AddScoped<IDialogService, DialogService>();

            // Property metadata (labels, required, limits) resolved from expressions
            services.AddVibeMetadata();

            return services;
        }
    }
}