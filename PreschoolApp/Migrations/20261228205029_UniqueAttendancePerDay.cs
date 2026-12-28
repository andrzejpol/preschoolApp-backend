using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PreschoolApp.Migrations
{
    /// <inheritdoc />
    public partial class UniqueAttendancePerDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendances_ChildId",
                table: "Attendances");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_ChildId_AttendanceDate",
                table: "Attendances",
                columns: new[] { "ChildId", "AttendanceDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendances_ChildId_AttendanceDate",
                table: "Attendances");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_ChildId",
                table: "Attendances",
                column: "ChildId");
        }
    }
}
