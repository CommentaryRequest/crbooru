using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRbooru.Migrations
{
    /// <inheritdoc />
    public partial class ExplicitUploadMediaAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UploadMediaAssets_MediaAssets_MediaAssetsId",
                table: "UploadMediaAssets");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets");

            migrationBuilder.DropIndex(
                name: "IX_UploadMediaAssets_UploadId",
                table: "UploadMediaAssets");

            migrationBuilder.RenameColumn(
                name: "MediaAssetsId",
                table: "UploadMediaAssets",
                newName: "MediaAssetId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets",
                columns: new[] { "UploadId", "MediaAssetId" });

            migrationBuilder.CreateIndex(
                name: "IX_UploadMediaAssets_MediaAssetId",
                table: "UploadMediaAssets",
                column: "MediaAssetId");

            migrationBuilder.AddForeignKey(
                name: "FK_UploadMediaAssets_MediaAssets_MediaAssetId",
                table: "UploadMediaAssets",
                column: "MediaAssetId",
                principalTable: "MediaAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UploadMediaAssets_MediaAssets_MediaAssetId",
                table: "UploadMediaAssets");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets");

            migrationBuilder.DropIndex(
                name: "IX_UploadMediaAssets_MediaAssetId",
                table: "UploadMediaAssets");

            migrationBuilder.RenameColumn(
                name: "MediaAssetId",
                table: "UploadMediaAssets",
                newName: "MediaAssetsId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets",
                columns: new[] { "MediaAssetsId", "UploadId" });

            migrationBuilder.CreateIndex(
                name: "IX_UploadMediaAssets_UploadId",
                table: "UploadMediaAssets",
                column: "UploadId");

            migrationBuilder.AddForeignKey(
                name: "FK_UploadMediaAssets_MediaAssets_MediaAssetsId",
                table: "UploadMediaAssets",
                column: "MediaAssetsId",
                principalTable: "MediaAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
