using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatAreWeEating.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudPendienteUnica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Una base que ya tenga pendientes repetidas no admitiría el índice. No se borra nada: se conserva la más
            // antigua y las sobrantes (también las de un permiso ya concedido) quedan Rechazadas con su motivo.
            migrationBuilder.Sql(@"
WITH Pendientes AS (
    SELECT Id, ROW_NUMBER() OVER (PARTITION BY SolicitanteId, Permiso ORDER BY FechaCreacion, Id) AS Orden
    FROM SolicitudesPermiso
    WHERE Estado = 'Pendiente'
)
UPDATE s
SET Estado = 'Rechazada', FechaResolucion = SYSUTCDATETIME(),
    MotivoRechazo = N'Solicitud duplicada, anulada automáticamente al actualizar el sistema.'
FROM SolicitudesPermiso s
JOIN Pendientes p ON p.Id = s.Id
WHERE p.Orden > 1
   OR EXISTS (SELECT 1 FROM PermisosConcedidos c WHERE c.UsuarioId = s.SolicitanteId AND c.Permiso = s.Permiso);");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesPermiso_SolicitanteId_Permiso",
                table: "SolicitudesPermiso",
                columns: new[] { "SolicitanteId", "Permiso" },
                unique: true,
                filter: "[Estado] = 'Pendiente'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SolicitudesPermiso_SolicitanteId_Permiso",
                table: "SolicitudesPermiso");
        }
    }
}
