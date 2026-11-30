using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EblueWorkPlan.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectApprovalHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "roster",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RosterId",
                table: "Locationn",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RosterId",
                table: "Departments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProjectApprovalHistories",
                columns: table => new
                {
                    ProjectApprovalHistoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    IdentityUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserEmail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoleName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActionDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProjectStatusId = table.Column<int>(type: "int", nullable: false),
                    RosterId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectApprovalHistories", x => x.ProjectApprovalHistoryId);
                    table.ForeignKey(
                        name: "FK_ProjectApprovalHistories_projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "projects",
                        principalColumn: "ProjectID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectApprovalHistories_roster_RosterId",
                        column: x => x.RosterId,
                        principalTable: "roster",
                        principalColumn: "RosterID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Locationn_RosterId",
                table: "Locationn",
                column: "RosterId");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_RosterId",
                table: "Departments",
                column: "RosterId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectApprovalHistories_ProjectId",
                table: "ProjectApprovalHistories",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectApprovalHistories_RosterId",
                table: "ProjectApprovalHistories",
                column: "RosterId");

            migrationBuilder.AddForeignKey(
                name: "FK_Departments_roster_RosterId",
                table: "Departments",
                column: "RosterId",
                principalTable: "roster",
                principalColumn: "RosterID");

            migrationBuilder.AddForeignKey(
                name: "FK_Locationn_roster_RosterId",
                table: "Locationn",
                column: "RosterId",
                principalTable: "roster",
                principalColumn: "RosterID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Departments_roster_RosterId",
                table: "Departments");

            migrationBuilder.DropForeignKey(
                name: "FK_Locationn_roster_RosterId",
                table: "Locationn");

            migrationBuilder.DropTable(
                name: "ProjectApprovalHistories");

            migrationBuilder.DropIndex(
                name: "IX_Locationn_RosterId",
                table: "Locationn");

            migrationBuilder.DropIndex(
                name: "IX_Departments_RosterId",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "roster");

            migrationBuilder.DropColumn(
                name: "RosterId",
                table: "Locationn");

            migrationBuilder.DropColumn(
                name: "RosterId",
                table: "Departments");
        }
    }
}
