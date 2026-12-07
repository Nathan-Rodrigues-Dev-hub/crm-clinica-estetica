using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkPublicoEOrigemDosLeads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Origem",
                table: "solicitacoes_atendimento",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ViaLinkPublico",
                table: "solicitacoes_atendimento",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Antes do link fixo, toda solicitação vinha de um link enviado pela equipe.
            migrationBuilder.Sql("UPDATE solicitacoes_atendimento SET \"Origem\" = 'equipe' WHERE \"Origem\" IS NULL;");

            migrationBuilder.AddColumn<string>(
                name: "CodigoPublico",
                table: "Clinicas",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LinkPublicoAtivo",
                table: "Clinicas",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_solicitacoes_atendimento_ClinicaId_DataEnvio",
                table: "solicitacoes_atendimento",
                columns: new[] { "ClinicaId", "DataEnvio" });

            migrationBuilder.CreateIndex(
                name: "IX_Clinicas_CodigoPublico",
                table: "Clinicas",
                column: "CodigoPublico",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_solicitacoes_atendimento_ClinicaId_DataEnvio",
                table: "solicitacoes_atendimento");

            migrationBuilder.DropIndex(
                name: "IX_Clinicas_CodigoPublico",
                table: "Clinicas");

            migrationBuilder.DropColumn(
                name: "Origem",
                table: "solicitacoes_atendimento");

            migrationBuilder.DropColumn(
                name: "ViaLinkPublico",
                table: "solicitacoes_atendimento");

            migrationBuilder.DropColumn(
                name: "CodigoPublico",
                table: "Clinicas");

            migrationBuilder.DropColumn(
                name: "LinkPublicoAtivo",
                table: "Clinicas");
        }
    }
}
