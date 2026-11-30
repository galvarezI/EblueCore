using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EblueWorkPlan.Migrations
{
    /// <inheritdoc />
    public partial class AddCapacityFundToProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "DepartmentID",
                table: "roster",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "CapacityFundId",
                table: "projects",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CapacityFunds",
                columns: table => new
                {
                    CapacityFundId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    capacityFundName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CapacityFunds", x => x.CapacityFundId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_roster_DepartmentID",
                table: "roster",
                column: "DepartmentID");

            migrationBuilder.CreateIndex(
                name: "IX_roster_LocationID",
                table: "roster",
                column: "LocationID");

            migrationBuilder.CreateIndex(
                name: "IX_projects_CapacityFundId",
                table: "projects",
                column: "CapacityFundId");

            migrationBuilder.AddForeignKey(
                name: "FK_projects_CapacityFunds_CapacityFundId",
                table: "projects",
                column: "CapacityFundId",
                principalTable: "CapacityFunds",
                principalColumn: "CapacityFundId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_roster_Departments_DepartmentID",
                table: "roster",
                column: "DepartmentID",
                principalTable: "Departments",
                principalColumn: "DepartmentID");

            migrationBuilder.AddForeignKey(
                name: "FK_roster_Locationn_LocationID",
                table: "roster",
                column: "LocationID",
                principalTable: "Locationn",
                principalColumn: "LocationID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_projects_CapacityFunds_CapacityFundId",
                table: "projects");

            migrationBuilder.DropForeignKey(
                name: "FK_roster_Departments_DepartmentID",
                table: "roster");

            migrationBuilder.DropForeignKey(
                name: "FK_roster_Locationn_LocationID",
                table: "roster");

            migrationBuilder.DropTable(
                name: "CapacityFunds");

            migrationBuilder.DropIndex(
                name: "IX_roster_DepartmentID",
                table: "roster");

            migrationBuilder.DropIndex(
                name: "IX_roster_LocationID",
                table: "roster");

            migrationBuilder.DropIndex(
                name: "IX_projects_CapacityFundId",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "CapacityFundId",
                table: "projects");

            migrationBuilder.AlterColumn<int>(
                name: "DepartmentID",
                table: "roster",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
