using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UrbanHazardMap.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVolunteerEventCreator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedById",
                table: "VolunteerEvents",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VolunteerEvents_CreatedById",
                table: "VolunteerEvents",
                column: "CreatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_VolunteerEvents_AspNetUsers_CreatedById",
                table: "VolunteerEvents",
                column: "CreatedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VolunteerEvents_AspNetUsers_CreatedById",
                table: "VolunteerEvents");

            migrationBuilder.DropIndex(
                name: "IX_VolunteerEvents_CreatedById",
                table: "VolunteerEvents");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "VolunteerEvents");
        }
    }
}
