using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutApp.Api.Migrations
{
    /// <summary>
    /// 種目の持ち主（UserId）を必須にするマイグレーション
    /// </summary>
    public partial class RequireExerciseUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 持ち主のいない種目が残っていれば、ユーザーが1人だけのときに限りその人へ引き継ぎ
            // ※ユーザーが0人・2人以上で残っている場合は、列の変更時に外部キー違反となりマイグレーションが失敗（データは変わらない）
            migrationBuilder.Sql(
                """
                UPDATE "Exercises"
                SET "UserId" = (SELECT "Id" FROM "AspNetUsers")
                WHERE "UserId" IS NULL AND (SELECT COUNT(*) FROM "AspNetUsers") = 1;
                """);

            // UserId を NOT NULL に変更
            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "Exercises",
                type: "TEXT",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // UserId を null 可に戻す
            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "Exercises",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT");
        }
    }
}
