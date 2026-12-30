using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UrbanHazardMap.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceMaxWithMinParticipants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxParticipants",
                table: "VolunteerEvents");

            migrationBuilder.AddColumn<int>(
                name: "MinParticipants",
                table: "VolunteerEvents",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MinParticipants",
                table: "VolunteerEvents");

            migrationBuilder.AddColumn<int>(
                name: "MaxParticipants",
                table: "VolunteerEvents",
                type: "integer",
                nullable: true);
        }
    }
}
