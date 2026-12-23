using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SANAA.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RequestReferenceSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "RequestReferenceSequence");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "RequestReferenceSequence");
        }
    }
}
