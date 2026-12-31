using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutApp.Api.Migrations
{
    /// <summary>
    /// 種目の初期値を「セット数・重量・回数の3列」から「セットごとの行（ExerciseDefaultSets）」に変更
    /// ※既にある種目は、旧3列の値をセット数ぶんの行にコピーしてから列を削除（データを失わないため）
    /// </summary>
    public partial class AddExerciseDefaultSets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 初期値のセットのテーブルを作成
            migrationBuilder.CreateTable(
                name: "ExerciseDefaultSets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ExerciseId = table.Column<int>(type: "INTEGER", nullable: false),
                    SetNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    Reps = table.Column<int>(type: "INTEGER", nullable: false),
                    Weight = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseDefaultSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExerciseDefaultSets_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseDefaultSets_ExerciseId_SetNumber",
                table: "ExerciseDefaultSets",
                columns: new[] { "ExerciseId", "SetNumber" },
                unique: true);

            // 既にある種目の旧3列の値を、セット数ぶんの行にコピー
            // ※1〜10 の連番を作り、DefaultSetCount 以下の番号だけ種目と組み合わせる
            migrationBuilder.Sql("""
                WITH RECURSIVE Numbers(N) AS (
                    SELECT 1
                    UNION ALL
                    SELECT N + 1 FROM Numbers WHERE N < 10
                )
                INSERT INTO "ExerciseDefaultSets" ("ExerciseId", "SetNumber", "Reps", "Weight")
                SELECT e."Id", n.N, e."DefaultReps", e."DefaultWeight"
                FROM "Exercises" AS e
                JOIN Numbers AS n ON n.N <= e."DefaultSetCount";
                """);

            // 旧3列を削除
            migrationBuilder.DropColumn(
                name: "DefaultReps",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "DefaultSetCount",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "DefaultWeight",
                table: "Exercises");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 旧3列を戻す
            migrationBuilder.AddColumn<int>(
                name: "DefaultReps",
                table: "Exercises",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DefaultSetCount",
                table: "Exercises",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "DefaultWeight",
                table: "Exercises",
                type: "REAL",
                nullable: true);

            // セット数は行の数、重量・回数は1セット目の値を旧3列に戻す
            migrationBuilder.Sql("""
                UPDATE "Exercises" SET
                    "DefaultSetCount" = (SELECT COUNT(*) FROM "ExerciseDefaultSets" AS s WHERE s."ExerciseId" = "Exercises"."Id"),
                    "DefaultReps" = COALESCE((SELECT s."Reps" FROM "ExerciseDefaultSets" AS s WHERE s."ExerciseId" = "Exercises"."Id" AND s."SetNumber" = 1), 0),
                    "DefaultWeight" = (SELECT s."Weight" FROM "ExerciseDefaultSets" AS s WHERE s."ExerciseId" = "Exercises"."Id" AND s."SetNumber" = 1);
                """);

            migrationBuilder.DropTable(
                name: "ExerciseDefaultSets");
        }
    }
}
