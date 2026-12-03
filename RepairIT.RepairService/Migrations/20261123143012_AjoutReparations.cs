using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RepairIT.RepairService.Migrations
{
    /// <inheritdoc />
    public partial class AjoutReparations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TypesReparation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Libelle = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TypesReparation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Reparations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DateDepot = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DateCloture = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Montant = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ClientId = table.Column<int>(type: "integer", nullable: false),
                    TypeReparationId = table.Column<int>(type: "integer", nullable: false),
                    OrdinateurId = table.Column<int>(type: "integer", nullable: false),
                    UtilisateurId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reparations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reparations_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reparations_TypesReparation_TypeReparationId",
                        column: x => x.TypeReparationId,
                        principalTable: "TypesReparation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reparations_ClientId",
                table: "Reparations",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Reparations_DateDepot",
                table: "Reparations",
                column: "DateDepot");

            migrationBuilder.CreateIndex(
                name: "IX_Reparations_Statut",
                table: "Reparations",
                column: "Statut");

            migrationBuilder.CreateIndex(
                name: "IX_Reparations_TypeReparationId",
                table: "Reparations",
                column: "TypeReparationId");

            migrationBuilder.CreateIndex(
                name: "IX_TypesReparation_Libelle",
                table: "TypesReparation",
                column: "Libelle",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Reparations");

            migrationBuilder.DropTable(
                name: "TypesReparation");
        }
    }
}
