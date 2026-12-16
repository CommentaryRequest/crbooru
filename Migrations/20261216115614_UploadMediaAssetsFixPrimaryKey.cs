using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CRbooru.Migrations
{
    /// <inheritdoc />
    public partial class UploadMediaAssetsFixPrimaryKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "UploadMediaAssets",
                type: "integer",
                nullable: false)
                .Annotation("Npgsql:ValueGenerationStrategy",
                    NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_UploadMediaAssets_UploadId",
                table: "UploadMediaAssets",
                column: "UploadId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets");

            migrationBuilder.DropIndex(
                name: "IX_UploadMediaAssets_UploadId",
                table: "UploadMediaAssets");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "UploadMediaAssets");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UploadMediaAssets",
                table: "UploadMediaAssets",
                columns: new[] { "UploadId", "MediaAssetId" });
        }
    }
}
