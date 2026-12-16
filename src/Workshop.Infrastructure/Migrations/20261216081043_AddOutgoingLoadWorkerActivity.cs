using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workshop.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOutgoingLoadWorkerActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "OutgoingLoadId",
                table: "WorkerActivities",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkerActivities_OutgoingLoadId",
                table: "WorkerActivities",
                column: "OutgoingLoadId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkerActivities_OneLoad",
                table: "WorkerActivities",
                sql: "[IncomingLoadId] IS NULL OR [OutgoingLoadId] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkerActivities_OutgoingLoads_OutgoingLoadId",
                table: "WorkerActivities",
                column: "OutgoingLoadId",
                principalTable: "OutgoingLoads",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkerActivities_OutgoingLoads_OutgoingLoadId",
                table: "WorkerActivities");

            migrationBuilder.DropIndex(
                name: "IX_WorkerActivities_OutgoingLoadId",
                table: "WorkerActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkerActivities_OneLoad",
                table: "WorkerActivities");

            migrationBuilder.DropColumn(
                name: "OutgoingLoadId",
                table: "WorkerActivities");
        }
    }
}
