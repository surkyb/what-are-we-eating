using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Hallazgo H4: un motivo de rechazo de más de 500 caracteres se aceptaba y fallaba al guardar en SQL Server con un
/// error 500 (RD-07). La base en memoria no limita longitudes, así que la regla se prueba donde vive: en la entidad.
/// </summary>
public class Hallazgo4MotivoLargoTests
{
    private static readonly string MotivoDe501 = new('x', 501);

    // H4
    [Fact]
    public void RechazarReceta_ConMotivoDeMasDe500Caracteres_SeRechazaYSigueEnRevision()
    {
        // Preparar
        var receta = new Receta { Id = Guid.NewGuid(), Estado = EstadoReceta.EnRevision, AutorId = Guid.NewGuid() };

        // Actuar
        var resultado = receta.Transicionar(EstadoReceta.Rechazada, Guid.NewGuid(), RolUsuario.Administrador, MotivoDe501);

        // Verificar
        Assert.Equal((false, EstadoReceta.EnRevision), (resultado == ResultadoReceta.Ok, receta.Estado));
    }

    // H4: el mismo defecto repetido en Gestión de permisos
    [Fact]
    public void RechazarSolicitud_ConMotivoDeMasDe500Caracteres_SeRechazaYSiguePendiente()
    {
        // Preparar
        var solicitud = SolicitudPermiso.Crear(Guid.NewGuid(), "directorio.consultar", DateTime.UtcNow);

        // Actuar
        var resultado = solicitud.Rechazar(Guid.NewGuid(), MotivoDe501, DateTime.UtcNow);

        // Verificar
        Assert.Equal((false, EstadoSolicitudPermiso.Pendiente), (resultado == ResultadoTransicion.Ok, solicitud.Estado));
    }
}
