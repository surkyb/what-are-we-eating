using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Services;
using WhatAreWeEating.Recetas.Interfaces;
using WhatAreWeEating.Infrastructure.Services;

namespace WhatAreWeEating.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // En ASP.NET Core, GetConnectionString("Default") busca la clave "ConnectionStrings:Default",
        // la cual se nutre automáticamente desde la variable de entorno ConnectionStrings__Default.
        var connectionString = configuration.GetConnectionString("Default");

        services.AddDbContext<AppDbContext>(options =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseSqlServer(connectionString);
            }
        });

        // Servicios transversales del Core
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IPasswordValidator, PasswordValidator>();
        services.AddSingleton<IEmailValidator, EmailValidator>();
        services.AddSingleton<ITokenService, TokenService>();

        // Servicio de autenticación y control de acceso
        services.AddScoped<IAuthService, AuthService>();

        // Sesiones y JWT. La clave se valida al resolver (la API la valida además al arrancar);
        // así el MailWorker no necesita Jwt__Key.
        services.AddSingleton(_ => JwtOptionsLoader.Cargar(configuration));
        services.AddScoped<ISesionService, SesionService>();

        // Administración de usuarios y siembra del primer administrador
        services.AddScoped<IUsuarioAdminService, UsuarioAdminService>();
        services.AddScoped<AdminSeeder>();
        services.AddScoped<DatosDemoSeeder>();

        // Gestión de permisos (solicitud, aprobación y aplicación automática)
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IPermisoService, PermisoService>();

        // Historial de auditoría: cada servicio agrega su registro y lo guarda junto con el cambio
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<IConsultaAuditoriaService, ConsultaAuditoriaService>();

        // Notificaciones (canal interno + correo en cola), consulta de la cola y reportes
        services.AddScoped<INotificacionService, NotificacionService>();
        services.AddScoped<ICorreoAdminService, CorreoAdminService>();
        services.AddScoped<IReporteService, ReporteService>();

        // Módulo de negocio de recetas (usa Gestión de permisos para la operación que requiere permiso)
        services.AddScoped<IRecetaService, RecetaService>();

        // Manejador de documentos (Documentos__Ruta apunta al volumen de archivos en el contenedor)
        services.AddSingleton(_ => DocumentoOptions.Cargar(configuration));
        services.AddScoped<IDocumentoService, DocumentoService>();

        // API externa de clima: la clave llega solo por OpenWeather__ApiKey (RD-10). Se quitan los logs del
        // cliente HTTP porque registrarian la URL completa, que lleva la clave en la consulta.
        services.AddHttpClient<IClimaService, OpenWeatherClimaService>(cliente =>
        {
            cliente.BaseAddress = new Uri(OpenWeatherClimaService.UrlBase);
            cliente.Timeout = TimeSpan.FromSeconds(8);
        }).RemoveAllLoggers();
        services.AddScoped<ISugerenciaRecetasService, SugerenciaRecetasService>();

        // Asistente de cocina: la clave del modelo llega solo por Llm__ApiKey (RD-10). Se quitan los logs del
        // cliente HTTP para no registrar las consultas del usuario ni los datos de su despensa.
        services.AddHttpClient<IClienteModelo, GeminiClienteModelo>(cliente =>
        {
            cliente.BaseAddress = new Uri(GeminiClienteModelo.UrlBase);
            cliente.Timeout = TimeSpan.FromSeconds(20);
        }).RemoveAllLoggers();
        services.AddScoped<IAsistenteService, AsistenteService>();

        return services;
    }
}
