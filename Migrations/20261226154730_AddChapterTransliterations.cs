using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ScriptiumBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddChapterTransliterations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mm_i_q_chapter__s_transliterations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    i_q_chapter_id = table.Column<short>(type: "smallint", nullable: false),
                    s_transliteration_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mm_i_q_chapter__s_transliterations", x => x.id);
                    table.ForeignKey(
                        name: "FK_mm_i_q_chapter__s_transliterations_i_q_chapter_i_q_chapter_~",
                        column: x => x.i_q_chapter_id,
                        principalTable: "i_q_chapter",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_mm_i_q_chapter__s_transliterations_s_transliteration_s_tran~",
                        column: x => x.s_transliteration_id,
                        principalTable: "s_transliteration",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_mm_i_q_chapter__s_transliterations_i_q_chapter_id_s_transli~",
                table: "mm_i_q_chapter__s_transliterations",
                columns: new[] { "i_q_chapter_id", "s_transliteration_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_mm_i_q_chapter__s_transliterations_s_transliteration_id",
                table: "mm_i_q_chapter__s_transliterations",
                column: "s_transliteration_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mm_i_q_chapter__s_transliterations");
        }
    }
}
