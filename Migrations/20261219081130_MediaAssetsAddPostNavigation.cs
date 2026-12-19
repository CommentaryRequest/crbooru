using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRbooru.Migrations
{
    /// <inheritdoc />
    public partial class MediaAssetsAddPostNavigation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Posts_MediaAssetId",
                table: "Posts");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_MediaAssetId",
                table: "Posts",
                column: "MediaAssetId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Posts_MediaAssetId",
                table: "Posts");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_MediaAssetId",
                table: "Posts",
                column: "MediaAssetId");
        }
    }
}
