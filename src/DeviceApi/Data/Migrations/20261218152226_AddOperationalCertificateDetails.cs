using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeviceApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOperationalCertificateDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "certificate_pem",
                table: "device_certificates",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "public_key_sha256",
                table: "device_certificates",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "certificate_pem",
                table: "device_certificates");

            migrationBuilder.DropColumn(
                name: "public_key_sha256",
                table: "device_certificates");
        }
    }
}
