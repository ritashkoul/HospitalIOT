using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeviceApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceListIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_devices_created_at_id",
                table: "devices",
                columns: new[] { "created_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_devices_hospital_id_department_status",
                table: "devices",
                columns: new[] { "hospital_id", "department", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_devices_created_at_id",
                table: "devices");

            migrationBuilder.DropIndex(
                name: "ix_devices_hospital_id_department_status",
                table: "devices");
        }
    }
}
