using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatAreWeEating.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FechaEmisionDeTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEmision",
                table: "TokensUnUso",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // Los tokens anteriores no guardaban la emisión: se deriva de su vigencia original
            // (30 minutos los códigos de recuperación, 24 horas los enlaces de activación)
            migrationBuilder.Sql(
                "UPDATE TokensUnUso SET FechaEmision = CASE Tipo WHEN 'RecuperacionPassword' THEN DATEADD(MINUTE, -30, FechaVencimiento) ELSE DATEADD(HOUR, -24, FechaVencimiento) END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaEmision",
                table: "TokensUnUso");
        }
    }
}
