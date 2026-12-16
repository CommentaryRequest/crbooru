using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CRbooru.Migrations
{
    /// <inheritdoc />
    public partial class AddArtistCommentaryVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ArtistCommentaryVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UpdaterId = table.Column<int>(type: "integer", nullable: false),
                    ArtistCommentaryId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NewOriginalTitle = table.Column<string>(type: "text", nullable: true),
                    OriginalTitleChanged = table.Column<bool>(type: "boolean", nullable: false),
                    NewOriginalDescription = table.Column<string>(type: "text", nullable: true),
                    OriginalDescriptionChanged = table.Column<bool>(type: "boolean", nullable: false),
                    NewTranslatedTitle = table.Column<string>(type: "text", nullable: true),
                    TranslatedTitleChanged = table.Column<bool>(type: "boolean", nullable: false),
                    NewTranslatedDescription = table.Column<string>(type: "text", nullable: true),
                    TranslatedDescriptionChanged = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArtistCommentaryVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ArtistCommentaryVersions_ArtistCommentaries_ArtistCommentar~",
                        column: x => x.ArtistCommentaryId,
                        principalTable: "ArtistCommentaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ArtistCommentaryVersions_Users_UpdaterId",
                        column: x => x.UpdaterId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArtistCommentaryVersions_ArtistCommentaryId",
                table: "ArtistCommentaryVersions",
                column: "ArtistCommentaryId");

            migrationBuilder.CreateIndex(
                name: "IX_ArtistCommentaryVersions_UpdaterId",
                table: "ArtistCommentaryVersions",
                column: "UpdaterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ArtistCommentaryVersions");
        }
    }
}
