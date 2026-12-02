using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatAreWeEating.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AuditoriaSoloInsercion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // RF-AUD-06 también en la base: aunque alguien use ExecuteUpdate, ExecuteDelete o SQL directo con la
            // conexión de la aplicación, el historial solo admite altas. Sin llaves foráneas, así que ningún
            // borrado en cascada pasa por aquí. No cubre TRUNCATE TABLE ni a quien pueda quitar el disparador.
            migrationBuilder.Sql(@"
CREATE TRIGGER TR_RegistrosAuditoria_SoloInsercion
ON RegistrosAuditoria
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 51000, N'El historial de auditoría no se puede modificar ni eliminar.', 1;
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER TR_RegistrosAuditoria_SoloInsercion");
        }
    }
}
