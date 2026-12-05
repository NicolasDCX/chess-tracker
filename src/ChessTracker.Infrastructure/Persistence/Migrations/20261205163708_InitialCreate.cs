using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChessTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Players",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastImportedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Players", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Games",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LichessId = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    PlayedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Rated = table.Column<bool>(type: "bit", nullable: false),
                    Variant = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Speed = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    PlayerColor = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    Result = table.Column<string>(type: "varchar(4)", unicode: false, maxLength: 4, nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    PlayerRating = table.Column<int>(type: "int", nullable: true),
                    PlayerRatingDiff = table.Column<int>(type: "int", nullable: true),
                    OpponentName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OpponentRating = table.Column<int>(type: "int", nullable: true),
                    OpeningEco = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    OpeningName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    OpeningFamily = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MoveCount = table.Column<int>(type: "int", nullable: false),
                    ClockInitialSeconds = table.Column<int>(type: "int", nullable: true),
                    ClockIncrementSeconds = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Games", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Games_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Games_PlayerId_LichessId",
                table: "Games",
                columns: new[] { "PlayerId", "LichessId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Games_PlayerId_PlayedAt",
                table: "Games",
                columns: new[] { "PlayerId", "PlayedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Games_PlayerId_Speed_PlayedAt",
                table: "Games",
                columns: new[] { "PlayerId", "Speed", "PlayedAt" })
                .Annotation("SqlServer:Include", new[] { "PlayerColor", "Result", "Rated", "PlayerRating", "PlayerRatingDiff" });

            migrationBuilder.CreateIndex(
                name: "IX_Players_Username",
                table: "Players",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Games");

            migrationBuilder.DropTable(
                name: "Players");
        }
    }
}
