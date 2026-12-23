using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Acanthus.Ccf.SampleApi.Locations.Migrations
{
    /// <inheritdoc />
    public partial class InitialLocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "location",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    locode = table.Column<string>(type: "char(5)", unicode: false, fixedLength: true, maxLength: 5, nullable: false),
                    country_code = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    country_name = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_ascii = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    subdivision_code = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: true),
                    subdivision_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    subdivision_type = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    status = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: true),
                    function_code = table.Column<string>(type: "char(8)", unicode: false, fixedLength: true, maxLength: 8, nullable: false),
                    is_port = table.Column<bool>(type: "bit", nullable: false),
                    is_rail_terminal = table.Column<bool>(type: "bit", nullable: false),
                    is_road_terminal = table.Column<bool>(type: "bit", nullable: false),
                    is_airport = table.Column<bool>(type: "bit", nullable: false),
                    is_postal_exchange = table.Column<bool>(type: "bit", nullable: false),
                    is_multimodal = table.Column<bool>(type: "bit", nullable: false),
                    is_fixed_transport = table.Column<bool>(type: "bit", nullable: false),
                    is_border_crossing = table.Column<bool>(type: "bit", nullable: false),
                    iata = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: true),
                    latitude = table.Column<decimal>(type: "decimal(8,5)", precision: 8, scale: 5, nullable: true),
                    longitude = table.Column<decimal>(type: "decimal(8,5)", precision: 8, scale: 5, nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    last_updated = table.Column<DateTime>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_location", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_location_country_code",
                table: "location",
                column: "country_code");

            migrationBuilder.CreateIndex(
                name: "IX_location_locode",
                table: "location",
                column: "locode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "location");
        }
    }
}
