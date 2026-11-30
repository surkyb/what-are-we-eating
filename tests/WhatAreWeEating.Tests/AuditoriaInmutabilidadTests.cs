using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// RF-AUD-06: ninguna operación expuesta modifica ni borra el historial. El rechazo al guardar se prueba en
/// <see cref="AuditoriaRegistroTests"/>.
/// </summary>
public class AuditoriaInmutabilidadTests
{
    [Fact]
    public async Task RutasDeLaApi_SobreElHistorial_SoloExisteLaConsulta()
    {
        // Preparar: se mapean todos los grupos de endpoints de la API, incluidos los que se agreguen después
        var builder = WebApplication.CreateBuilder();
        RegistrarServiciosDeLaApi(builder.Services);
        await using var app = builder.Build();
        var mapeadores = typeof(AuditoriaEndpoints).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.Name.StartsWith("Map") && m.Name.EndsWith("Endpoints"));
        foreach (var mapeador in mapeadores) mapeador.Invoke(null, [app]);

        // Actuar
        var sobreElHistorial = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(f => f.Endpoints).OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.Contains("auditoria", StringComparison.OrdinalIgnoreCase))
            .Select(e => $"{string.Join(",", e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods)} {e.RoutePattern.RawText}")
            .ToList();

        // Verificar
        Assert.Equal(["GET /admin/auditoria/"], sobreElHistorial);
    }

    [Fact]
    public void ServiciosDeAuditoria_SoloOfrecenAgregarYConsultar()
    {
        // Preparar
        Type[] servicios = [typeof(IAuditoriaService), typeof(IConsultaAuditoriaService)];

        // Actuar
        var operaciones = servicios.SelectMany(s => s.GetMethods()).Select(m => m.Name).Order().ToList();

        // Verificar
        Assert.Equal(["ConsultarAsync", "Registrar"], operaciones);
    }

    [Fact]
    public void RegistroDeAuditoria_NoTieneModificacionPublica()
    {
        // Preparar
        var propiedades = typeof(RegistroAuditoria).GetProperties();

        // Actuar
        var modificables = propiedades.Where(p => p.SetMethod is { IsPublic: true }).Select(p => p.Name).ToList();

        // Verificar
        Assert.Empty(modificables);
    }

    [Fact]
    public void CodigoDeLaAplicacion_SoloElRegistroYLaConsultaAccedenAlHistorial()
    {
        // Preparar: cualquier otro archivo que toque la tabla podría esconder un borrado o una edición,
        // incluidos ExecuteUpdate, ExecuteDelete y SQL directo, que el control del contexto no detiene
        var fuentes = Directory.GetFiles(Path.Combine(RaizDelRepositorio(), "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj|Migrations)[\\/]"));
        var acceso = new Regex(@"\bRegistrosAuditoria\b|Set<RegistroAuditoria>");

        // Actuar
        var archivos = fuentes.Where(f => acceso.IsMatch(File.ReadAllText(f))).Select(Path.GetFileName).Order().ToList();

        // Verificar
        Assert.Equal(["AppDbContext.cs", "AuditoriaService.cs", "ConsultaAuditoriaService.cs",
            "RegistroAuditoriaConfiguration.cs"], archivos);
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "WhatAreWeEating.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new DirectoryNotFoundException("No se encontró la raíz del repositorio.");
    }

    // Solo hace falta que las rutas se puedan mapear: ningún servicio se llega a construir
    private static void RegistrarServiciosDeLaApi(IServiceCollection servicios)
    {
        var interfaces = typeof(IAuditoriaService).Assembly.GetTypes()
            .Concat(typeof(Recetas.Interfaces.IRecetaService).Assembly.GetTypes())
            .Where(t => t is { IsInterface: true, IsPublic: true });
        foreach (var tipo in interfaces)
        {
            servicios.AddScoped(tipo, _ => throw new NotSupportedException());
        }

        servicios.AddSingleton<Infrastructure.Services.DocumentoOptions>(_ => throw new NotSupportedException());
    }
}
