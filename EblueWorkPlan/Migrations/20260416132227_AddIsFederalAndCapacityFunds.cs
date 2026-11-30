using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EblueWorkPlan.Migrations
{
    /// <inheritdoc />
    public partial class AddIsFederalAndCapacityFunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Objectives2",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "Objectives3",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "Objectives4",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "Objectives5",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "Objectives6",
                table: "projects");

            migrationBuilder.AddColumn<bool>(
                name: "IsFederal",
                table: "projects",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "capacityFunds",
                table: "projects",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsFederal",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "capacityFunds",
                table: "projects");

            migrationBuilder.AddColumn<string>(
                name: "Objectives2",
                table: "projects",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Objectives3",
                table: "projects",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Objectives4",
                table: "projects",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Objectives5",
                table: "projects",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Objectives6",
                table: "projects",
                type: "text",
                nullable: true);
        }
    }
}
