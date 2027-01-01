using WorkoutApp.Api.Data;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Services;

/// <summary>
/// ExerciseService のテスト
/// </summary>
public class ExerciseServiceTests : SqliteServiceTestBase
{
    #region 一覧（F-06）

    /// <summary>
    /// 区分で絞り込まれ、登録順に並ぶこと
    /// </summary>
    [Fact]
    public async Task GetList_WithCategory_ReturnsOnlyThatCategoryInIdOrder()
    {
        // Arrange（準備）
        await CreateExerciseAsync("ベンチプレス", Category.Free);
        await CreateExerciseAsync("チェストプレス", Category.Machine);
        await CreateExerciseAsync("スクワット", Category.Free, BodyPart.Legs);

        // Act（実行）
        using WorkoutDbContext db = CreateDbContext();
        IReadOnlyList<ExerciseResponse> list = await new ExerciseService(db).GetListAsync(UserA, Category.Free);

        // Assert（検証）
        Assert.Equal(["ベンチプレス", "スクワット"], list.Select(e => e.Name));
    }

    /// <summary>
    /// 削除済みの種目は一覧に出ないこと
    /// </summary>
    [Fact]
    public async Task GetList_ExcludesDeletedExercises()
    {
        // Arrange（準備）
        ExerciseResponse deleted = await CreateExerciseAsync("消す種目");
        await CreateExerciseAsync("残す種目");
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new ExerciseService(db).DeleteAsync(UserA, deleted.Id);
        }

        // Act（実行）
        using WorkoutDbContext checkDb = CreateDbContext();
        IReadOnlyList<ExerciseResponse> list = await new ExerciseService(checkDb).GetListAsync(UserA, Category.Free);

        // Assert（検証）
        Assert.Equal(["残す種目"], list.Select(e => e.Name));
    }

    #endregion

    #region 登録・更新

    /// <summary>
    /// 登録時に名前の前後の空白を除き、空欄のURL・メモは null で保存すること
    /// </summary>
    [Fact]
    public async Task Create_TrimsNameAndStoresBlankOptionalsAsNull()
    {
        // Act（実行）
        using WorkoutDbContext db = CreateDbContext();
        ExerciseResponse created = await new ExerciseService(db).CreateAsync(UserA, new SaveExerciseRequest
        {
            Name = "  ベンチプレス  ",
            Category = Category.Free,
            BodyPart = BodyPart.Chest,
            DefaultSets = TestSets.Create(3, 10, 60),
            Url = " ",
            Memo = "",
        });

        // Assert（検証）
        using WorkoutDbContext checkDb = CreateDbContext();
        ExerciseResponse? saved = await new ExerciseService(checkDb).GetByIdAsync(UserA, created.Id);
        Assert.NotNull(saved);
        Assert.Equal("ベンチプレス", saved.Name);
        Assert.Equal(3, saved.DefaultSets.Count);
        Assert.Null(saved.Url);
        Assert.Null(saved.Memo);
    }

    /// <summary>
    /// 削除済みの種目は更新できないこと
    /// </summary>
    [Fact]
    public async Task Update_DeletedExercise_ReturnsFalse()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();
        using WorkoutDbContext db = CreateDbContext();
        var service = new ExerciseService(db);
        await service.DeleteAsync(UserA, exercise.Id);

        // Act（実行）
        bool updated = await service.UpdateAsync(UserA, exercise.Id, new SaveExerciseRequest
        {
            Name = "変更",
            Category = Category.Free,
            BodyPart = BodyPart.Chest,
            DefaultSets = TestSets.Create(3, 10, 60),
        });

        // Assert（検証）
        Assert.False(updated);
    }

    #endregion

    #region 削除（F-09）

    /// <summary>
    /// 削除すると取得できなくなり、2回目の削除は false になること
    /// </summary>
    [Fact]
    public async Task Delete_HidesExerciseAndSecondDeleteReturnsFalse()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();
        using WorkoutDbContext db = CreateDbContext();
        var service = new ExerciseService(db);

        // Act（実行）
        bool first = await service.DeleteAsync(UserA, exercise.Id);
        bool second = await service.DeleteAsync(UserA, exercise.Id);

        // Assert（検証）
        Assert.True(first);
        Assert.False(second);
        Assert.Null(await service.GetByIdAsync(UserA, exercise.Id));
    }

    /// <summary>
    /// 削除は論理削除で、行はDBに残ること
    /// </summary>
    [Fact]
    public async Task Delete_KeepsRowWithIsDeletedFlag()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();

        // Act（実行）
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new ExerciseService(db).DeleteAsync(UserA, exercise.Id);
        }

        // Assert（検証）
        using WorkoutDbContext checkDb = CreateDbContext();
        var row = checkDb.Exercises.Single(e => e.Id == exercise.Id);
        Assert.True(row.IsDeleted);
    }

    #endregion

    #region ユーザーごとの分離（F-21）

    /// <summary>
    /// 一覧にはログイン中のユーザーの種目だけが出ること
    /// </summary>
    [Fact]
    public async Task GetList_ReturnsOnlyOwnExercises()
    {
        // Arrange（準備）
        await CreateExerciseAsync("Aの種目", userId: UserA);
        await CreateExerciseAsync("Bの種目", userId: UserB);

        // Act（実行）
        using WorkoutDbContext db = CreateDbContext();
        IReadOnlyList<ExerciseResponse> list = await new ExerciseService(db).GetListAsync(UserB, null);

        // Assert（検証）
        Assert.Equal(["Bの種目"], list.Select(e => e.Name));
    }

    /// <summary>
    /// ほかのユーザーの種目は取得・更新・削除できないこと
    /// </summary>
    [Fact]
    public async Task OtherUsersExercise_CannotBeReadUpdatedOrDeleted()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync("Aの種目", userId: UserA);
        using WorkoutDbContext db = CreateDbContext();
        var service = new ExerciseService(db);

        // Act（実行）
        ExerciseResponse? found = await service.GetByIdAsync(UserB, exercise.Id);
        bool updated = await service.UpdateAsync(UserB, exercise.Id, new SaveExerciseRequest
        {
            Name = "乗っ取り",
            Category = Category.Free,
            BodyPart = BodyPart.Chest,
            DefaultSets = TestSets.Create(1, 10, 60),
        });
        bool deleted = await service.DeleteAsync(UserB, exercise.Id);

        // Assert（検証）
        Assert.Null(found);
        Assert.False(updated);
        Assert.False(deleted);
        using WorkoutDbContext checkDb = CreateDbContext();
        var row = checkDb.Exercises.Single(e => e.Id == exercise.Id);
        Assert.Equal("Aの種目", row.Name);
        Assert.False(row.IsDeleted);
    }

    #endregion
}
