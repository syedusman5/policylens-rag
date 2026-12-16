using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace policylens.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddContentToDocumentChunk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Content",
                table: "DocumentChunks",
                type: "text",
                nullable: true,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Content",
                table: "DocumentChunks");
        }
    }
}
