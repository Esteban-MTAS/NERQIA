using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NERQIA.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLegacyArsSimulationFlag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSimulated",
                table: "ArsProviders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSimulated",
                table: "ArsProviders",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
