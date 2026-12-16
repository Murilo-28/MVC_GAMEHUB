using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MVC_GAMEHUB.Migrations
{
    /// <inheritdoc />
    public partial class Chats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Amizades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitanteId = table.Column<int>(type: "int", nullable: false),
                    DestinatarioId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Data = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Amizades", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mensagens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RemetenteId = table.Column<int>(type: "int", nullable: false),
                    RemetenteNome = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DestinatarioId = table.Column<int>(type: "int", nullable: true),
                    JogoId = table.Column<int>(type: "int", nullable: true),
                    Texto = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Data = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mensagens", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Amizades_SolicitanteId_DestinatarioId",
                table: "Amizades",
                columns: new[] { "SolicitanteId", "DestinatarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_Mensagens_JogoId_Data",
                table: "Mensagens",
                columns: new[] { "JogoId", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Mensagens_RemetenteId_DestinatarioId_Data",
                table: "Mensagens",
                columns: new[] { "RemetenteId", "DestinatarioId", "Data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Amizades");

            migrationBuilder.DropTable(
                name: "Mensagens");
        }
    }
}
