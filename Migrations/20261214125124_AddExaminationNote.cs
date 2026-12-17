using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class AddExaminationNote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VaccineRecords_PetId",
                table: "VaccineRecords");

            migrationBuilder.DropColumn(
                name: "ExaminationNote",
                table: "Appointments");

            migrationBuilder.CreateTable(
                name: "ExaminationNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AppointmentId = table.Column<int>(type: "INTEGER", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Diagnosis = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Prescription = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExaminationNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExaminationNotes_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VaccineRecords_PetId_NextDoseDate",
                table: "VaccineRecords",
                columns: new[] { "PetId", "NextDoseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ExaminationNotes_AppointmentId",
                table: "ExaminationNotes",
                column: "AppointmentId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExaminationNotes");

            migrationBuilder.DropIndex(
                name: "IX_VaccineRecords_PetId_NextDoseDate",
                table: "VaccineRecords");

            migrationBuilder.AddColumn<string>(
                name: "ExaminationNote",
                table: "Appointments",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VaccineRecords_PetId",
                table: "VaccineRecords",
                column: "PetId");
        }
    }
}
