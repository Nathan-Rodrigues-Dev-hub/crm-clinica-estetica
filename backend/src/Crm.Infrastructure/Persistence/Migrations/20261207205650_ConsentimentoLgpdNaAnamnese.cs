using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConsentimentoLgpdNaAnamnese : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ConsentimentoDadosSaude",
                table: "anamneses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataHoraConsentimento",
                table: "anamneses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VersaoTermo",
                table: "anamneses",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConsentimentoDadosSaude",
                table: "anamneses");

            migrationBuilder.DropColumn(
                name: "DataHoraConsentimento",
                table: "anamneses");

            migrationBuilder.DropColumn(
                name: "VersaoTermo",
                table: "anamneses");
        }
    }
}
