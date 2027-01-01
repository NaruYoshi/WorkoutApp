using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Entities;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Services;

/// <summary>
/// OrphanDataClaimer（持ち主のいない種目の引き継ぎ）のテスト
/// ※テストの共通処理でユーザーA・Bの2人が登録済み
/// </summary>
public class OrphanDataClaimerTests : SqliteServiceTestBase
{
    #region 引き継ぎ

    /// <summary>
    /// ユーザーが1人だけなら、持ち主のいない種目がその人のものになること
    /// </summary>
    [Fact]
    public async Task ClaimOrphans_SingleUser_AssignsExercises()
    {
        // Arrange（準備）
        await RemoveUserAsync(UserB);
        int orphanId = await CreateOrphanExerciseAsync();

        // Act（実行）
        int count = await ClaimAsync();

        // Assert（検証）
        Assert.Equal(1, count);
        using WorkoutDbContext checkDb = CreateDbContext();
        Assert.Equal(UserA, checkDb.Exercises.Single(e => e.Id == orphanId).UserId);
    }

    /// <summary>
    /// ユーザーが2人以上なら、誰のものか決められないので何もしないこと
    /// </summary>
    [Fact]
    public async Task ClaimOrphans_MultipleUsers_DoesNothing()
    {
        // Arrange（準備）
        int orphanId = await CreateOrphanExerciseAsync();

        // Act（実行）
        int count = await ClaimAsync();

        // Assert（検証）
        Assert.Equal(0, count);
        using WorkoutDbContext checkDb = CreateDbContext();
        Assert.Null(checkDb.Exercises.Single(e => e.Id == orphanId).UserId);
    }

    /// <summary>
    /// 書き換えるのは持ち主のいない種目だけで、持ち主のいる種目は数に入らないこと
    /// </summary>
    [Fact]
    public async Task ClaimOrphans_UpdatesOnlyOrphans()
    {
        // Arrange（準備）
        await CreateExerciseAsync(userId: UserB);
        int orphanId = await CreateOrphanExerciseAsync();
        await RemoveUserAsync(UserA);

        // Act（実行）
        int count = await ClaimAsync();

        // Assert（検証）
        Assert.Equal(1, count);
        using WorkoutDbContext checkDb = CreateDbContext();
        Assert.Equal(UserB, checkDb.Exercises.Single(e => e.Id == orphanId).UserId);
    }

    #endregion

    #region 共通メソッド

    /// <summary>
    /// 新しい DbContext で引き継ぎを実行
    /// </summary>
    /// <returns>引き継いだ種目の件数</returns>
    private async Task<int> ClaimAsync()
    {
        using WorkoutDbContext db = CreateDbContext();
        return await new OrphanDataClaimer(db, NullLogger<OrphanDataClaimer>.Instance).ClaimAsync();
    }

    /// <summary>
    /// 持ち主のいない種目（ログイン機能を入れる前のデータ）を登録
    /// </summary>
    /// <returns>登録した種目のID</returns>
    private async Task<int> CreateOrphanExerciseAsync()
    {
        using WorkoutDbContext db = CreateDbContext();
        var exercise = new Exercise { Name = "昔の種目", Category = Category.Free, BodyPart = BodyPart.Chest, UserId = null };
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();
        return exercise.Id;
    }

    /// <summary>
    /// ユーザーを削除（ユーザーが1人だけの状態にする）
    /// ※種目を持っているユーザーは外部キーで消せないため、種目のないユーザーを指定
    /// </summary>
    /// <param name="userId">削除するユーザーID</param>
    private async Task RemoveUserAsync(string userId)
    {
        using WorkoutDbContext db = CreateDbContext();
        await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
    }

    #endregion
}
