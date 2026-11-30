using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EblueWorkPlan.Migrations
{
    /// <inheritdoc />
    public partial class FundsUseSubstation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK__funds__LocationI__6383C8BA",
                table: "funds");

            migrationBuilder.RenameColumn(
                name: "LocationID",
                table: "funds",
                newName: "SubstationId");

            migrationBuilder.RenameIndex(
                name: "IX_funds_LocationID",
                table: "funds",
                newName: "IX_funds_SubstationId");

            migrationBuilder.AddColumn<int>(
                name: "LocationnLocationId",
                table: "funds",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_funds_LocationnLocationId",
                table: "funds",
                column: "LocationnLocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_funds_Locationn_LocationnLocationId",
                table: "funds",
                column: "LocationnLocationId",
                principalTable: "Locationn",
                principalColumn: "LocationID");

            migrationBuilder.AddForeignKey(
                name: "FK_funds_Substacion_SubstationId",
                table: "funds",
                column: "SubstationId",
                principalTable: "Substacion",
                principalColumn: "SubstationID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_funds_Locationn_LocationnLocationId",
                table: "funds");

            migrationBuilder.DropForeignKey(
                name: "FK_funds_Substacion_SubstationId",
                table: "funds");

            migrationBuilder.DropIndex(
                name: "IX_funds_LocationnLocationId",
                table: "funds");

            migrationBuilder.DropColumn(
                name: "LocationnLocationId",
                table: "funds");

            migrationBuilder.RenameColumn(
                name: "SubstationId",
                table: "funds",
                newName: "LocationID");

            migrationBuilder.RenameIndex(
                name: "IX_funds_SubstationId",
                table: "funds",
                newName: "IX_funds_LocationID");

            migrationBuilder.AddForeignKey(
                name: "FK__funds__LocationI__6383C8BA",
                table: "funds",
                column: "LocationID",
                principalTable: "Locationn",
                principalColumn: "LocationID");
        }
    }
}
