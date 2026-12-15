using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workshop.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIncomingLoadWorkerActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "IncomingLoadId",
                table: "WorkerActivities",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkerActivities_IncomingLoadId",
                table: "WorkerActivities",
                column: "IncomingLoadId");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkerActivities_IncomingLoads_IncomingLoadId",
                table: "WorkerActivities",
                column: "IncomingLoadId",
                principalTable: "IncomingLoads",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkerActivities_IncomingLoads_IncomingLoadId",
                table: "WorkerActivities");

            migrationBuilder.DropIndex(
                name: "IX_WorkerActivities_IncomingLoadId",
                table: "WorkerActivities");

            migrationBuilder.DropColumn(
                name: "IncomingLoadId",
                table: "WorkerActivities");
        }
    }
}
