using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Services;

/// <summary>
/// RecordService のテスト
/// </summary>
public class RecordServiceTests : SqliteServiceTestBase
{
    #region フィールド

    /// <summary>
    /// テストで使う日付
    /// </summary>
    private static readonly DateOnly Day = new(2026, 12, 28);

    #endregion

    #region 追加（F-10）

    /// <summary>
    /// 種目のセット数ぶんのセットが種目の回数・重量で作られ、URLに種目のURLが入ること
    /// </summary>
    [Fact]
    public async Task Create_BuildsSetsFromExerciseDefaultsAndCopiesUrl()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(setCount: 4, weight: 62.5, reps: 8, url: "https://example.com/bench");

        // Act（実行）
        RecordDetailResponse created = await CreateRecordAsync(Day, exercise.Id);

        // Assert（検証）
        using WorkoutDbContext db = CreateDbContext();
        RecordDetailResponse? saved = await new RecordService(db).GetByIdAsync(UserA, created.Id);
        Assert.NotNull(saved);
        Assert.Equal([1, 2, 3, 4], saved.Sets.Select(s => s.SetNumber));
        Assert.All(saved.Sets, s =>
        {
            Assert.Equal(8, s.Reps);
            Assert.Equal(62.5, s.Weight);
        });
        Assert.Equal("https://example.com/bench", saved.Url);
        Assert.Null(saved.Memo);
    }

    /// <summary>
    /// 2回目以降は、その種目で最後に登録した記録のセット数・回数・重量を引き継ぐこと
    /// </summary>
    [Fact]
    public async Task Create_CopiesSetsFromLastRecordOfSameExercise()
    {
        // Arrange（準備）（初期値は3セット。1回目の記録を2セットに変えて保存）
        ExerciseResponse exercise = await CreateExerciseAsync(setCount: 3, weight: 60, reps: 10);
        ExerciseResponse other = await CreateExerciseAsync("スクワット", bodyPart: BodyPart.Legs, setCount: 5, weight: 80, reps: 5);
        RecordDetailResponse first = await CreateRecordAsync(Day, exercise.Id);
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new RecordService(db).UpdateAsync(UserA, first.Id, new UpdateRecordRequest
            {
                Sets =
                [
                    new SetRequest { SetNumber = 1, Reps = 8, Weight = 65 },
                    new SetRequest { SetNumber = 2, Reps = 6, Weight = 67.5 },
                ],
            });
        }

        // 別の種目の記録は、引き継ぎに影響しない
        await CreateRecordAsync(Day, other.Id);

        // Act（実行）
        RecordDetailResponse second = await CreateRecordAsync(Day.AddDays(2), exercise.Id);

        // Assert（検証）
        Assert.Equal([new SetResponse(1, 8, 65), new SetResponse(2, 6, 67.5)], second.Sets);
    }

    /// <summary>
    /// 同じ日に同じ種目を2回追加すると、記録が2件になること
    /// </summary>
    [Fact]
    public async Task Create_SameExerciseTwice_CreatesTwoRecords()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();

        // Act（実行）
        await CreateRecordAsync(Day, exercise.Id);
        await CreateRecordAsync(Day, exercise.Id);

        // Assert（検証）
        using WorkoutDbContext db = CreateDbContext();
        IReadOnlyList<RecordSummaryResponse> list = await new RecordService(db).GetListByDateAsync(UserA, Day);
        Assert.Equal(2, list.Count);
    }

    /// <summary>
    /// 存在しない種目では記録を追加できないこと
    /// </summary>
    [Fact]
    public async Task Create_UnknownExercise_ReturnsNull()
    {
        // Act（実行）
        using WorkoutDbContext db = CreateDbContext();
        RecordDetailResponse? created = await new RecordService(db).CreateAsync(UserA,
            new CreateRecordRequest { Date = Day, ExerciseId = 99 });

        // Assert（検証）
        Assert.Null(created);
    }

    #endregion

    #region 更新（F-11、F-13）

    /// <summary>
    /// セットを 3 → 2 にして保存すると、3セット目が消えること
    /// </summary>
    [Fact]
    public async Task Update_ThreeSetsToTwo_RemovesThirdSet()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(setCount: 3);
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id);

        // Act（実行）
        UpdateRecordResult result;
        using (WorkoutDbContext db = CreateDbContext())
        {
            result = await new RecordService(db).UpdateAsync(UserA, record.Id, new UpdateRecordRequest
            {
                Sets =
                [
                    new SetRequest { SetNumber = 1, Reps = 10, Weight = 60 },
                    new SetRequest { SetNumber = 2, Reps = 8, Weight = 65 },
                ],
            });
        }

        // Assert（検証）
        Assert.Equal(UpdateRecordResult.Updated, result);
        using WorkoutDbContext checkDb = CreateDbContext();
        RecordDetailResponse? saved = await new RecordService(checkDb).GetByIdAsync(UserA, record.Id);
        Assert.NotNull(saved);
        Assert.Equal(
            [new SetResponse(1, 10, 60), new SetResponse(2, 8, 65)],
            saved.Sets);

        // 消したセットがDBに残っていないことも確認
        Assert.Equal(2, await checkDb.WorkoutRecordSets.CountAsync());
    }

    /// <summary>
    /// セットを 2 → 4 にして保存すると、2件増えること
    /// </summary>
    [Fact]
    public async Task Update_TwoSetsToFour_AddsTwoSets()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(setCount: 2);
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id);

        // Act（実行）
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new RecordService(db).UpdateAsync(UserA, record.Id, new UpdateRecordRequest
            {
                Sets =
                [
                    new SetRequest { SetNumber = 1, Reps = 10, Weight = 60 },
                    new SetRequest { SetNumber = 2, Reps = 10, Weight = 60 },
                    new SetRequest { SetNumber = 3, Reps = 8, Weight = 60 },
                    new SetRequest { SetNumber = 4, Reps = 6, Weight = 60 },
                ],
            });
        }

        // Assert（検証）
        using WorkoutDbContext checkDb = CreateDbContext();
        RecordDetailResponse? saved = await new RecordService(checkDb).GetByIdAsync(UserA, record.Id);
        Assert.NotNull(saved);
        Assert.Equal([1, 2, 3, 4], saved.Sets.Select(s => s.SetNumber));
        Assert.Equal([10, 10, 8, 6], saved.Sets.Select(s => s.Reps));
    }

    /// <summary>
    /// URLとメモを更新できること
    /// </summary>
    [Fact]
    public async Task Update_ChangesUrlAndMemo()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(setCount: 1, url: "https://example.com/old");
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id);

        // Act（実行）
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new RecordService(db).UpdateAsync(UserA, record.Id, new UpdateRecordRequest
            {
                Url = "https://example.com/new",
                Memo = "フォーム良好",
                Sets = [new SetRequest { SetNumber = 1, Reps = 10, Weight = 60 }],
            });
        }

        // Assert（検証）
        using WorkoutDbContext checkDb = CreateDbContext();
        RecordDetailResponse? saved = await new RecordService(checkDb).GetByIdAsync(UserA, record.Id);
        Assert.NotNull(saved);
        Assert.Equal("https://example.com/new", saved.Url);
        Assert.Equal("フォーム良好", saved.Memo);
    }

    /// <summary>
    /// 自重以外の種目で重量が空のセットがあると、保存しないこと
    /// </summary>
    [Fact]
    public async Task Update_MissingWeightForFreeExercise_ReturnsWeightRequired()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(category: Category.Free, setCount: 1);
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id);

        // Act（実行）
        using WorkoutDbContext db = CreateDbContext();
        UpdateRecordResult result = await new RecordService(db).UpdateAsync(UserA, record.Id, new UpdateRecordRequest
        {
            Sets = [new SetRequest { SetNumber = 1, Reps = 10, Weight = null }],
        });

        // Assert（検証）
        Assert.Equal(UpdateRecordResult.WeightRequired, result);
    }

    /// <summary>
    /// 存在しない記録は更新できないこと
    /// </summary>
    [Fact]
    public async Task Update_UnknownRecord_ReturnsNotFound()
    {
        // Act（実行）
        using WorkoutDbContext db = CreateDbContext();
        UpdateRecordResult result = await new RecordService(db).UpdateAsync(UserA, 99, new UpdateRecordRequest
        {
            Sets = [new SetRequest { SetNumber = 1, Reps = 10, Weight = 60 }],
        });

        // Assert（検証）
        Assert.Equal(UpdateRecordResult.NotFound, result);
    }

    #endregion

    #region 種目の変更・削除との関係（F-08、F-09）

    /// <summary>
    /// 種目の名前と部位を更新すると、既にある記録の詳細と一覧にも反映されること
    /// </summary>
    [Fact]
    public async Task ExerciseUpdate_IsReflectedInExistingRecords()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync("ベンチプレ", bodyPart: BodyPart.Chest);
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id);

        // Act（実行）
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new ExerciseService(db).UpdateAsync(UserA, exercise.Id, new SaveExerciseRequest
            {
                Name = "インクラインベンチプレス",
                Category = Category.Free,
                BodyPart = BodyPart.Shoulders,
                DefaultSets = TestSets.Create(3, 10, 50),
            });
        }

        // Assert（検証）
        using WorkoutDbContext checkDb = CreateDbContext();
        var service = new RecordService(checkDb);
        RecordDetailResponse? detail = await service.GetByIdAsync(UserA, record.Id);
        Assert.NotNull(detail);
        Assert.Equal("インクラインベンチプレス", detail.ExerciseName);
        Assert.Equal(BodyPart.Shoulders, detail.BodyPart);

        RecordSummaryResponse summary = Assert.Single(await service.GetListByDateAsync(UserA, Day));
        Assert.Equal("インクラインベンチプレス", summary.ExerciseName);
    }

    /// <summary>
    /// 削除した種目を使った記録も、記録一覧と詳細に出続けること
    /// </summary>
    [Fact]
    public async Task ExerciseDelete_KeepsExistingRecordsVisible()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync("ベンチプレス");
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id);

        // Act（実行）
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new ExerciseService(db).DeleteAsync(UserA, exercise.Id);
        }

        // Assert（検証）
        using WorkoutDbContext checkDb = CreateDbContext();
        var service = new RecordService(checkDb);
        Assert.Equal("ベンチプレス", Assert.Single(await service.GetListByDateAsync(UserA, Day)).ExerciseName);
        Assert.NotNull(await service.GetByIdAsync(UserA, record.Id));
    }

    /// <summary>
    /// 削除した種目では記録を追加できないこと
    /// </summary>
    [Fact]
    public async Task Create_DeletedExercise_ReturnsNull()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();
        using WorkoutDbContext db = CreateDbContext();
        await new ExerciseService(db).DeleteAsync(UserA, exercise.Id);

        // Act（実行）
        RecordDetailResponse? created = await new RecordService(db).CreateAsync(UserA,
            new CreateRecordRequest { Date = Day, ExerciseId = exercise.Id });

        // Assert（検証）
        Assert.Null(created);
    }

    #endregion

    #region 削除（F-14）

    /// <summary>
    /// 記録を削除するとセットも消えること
    /// </summary>
    [Fact]
    public async Task Delete_RemovesRecordAndItsSets()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(setCount: 3);
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id);

        // Act（実行）
        bool deleted;
        using (WorkoutDbContext db = CreateDbContext())
        {
            deleted = await new RecordService(db).DeleteAsync(UserA, record.Id);
        }

        // Assert（検証）
        Assert.True(deleted);
        using WorkoutDbContext checkDb = CreateDbContext();
        Assert.Equal(0, await checkDb.WorkoutRecords.CountAsync());
        Assert.Equal(0, await checkDb.WorkoutRecordSets.CountAsync());
    }

    #endregion

    #region ユーザーごとの分離（F-21）

    /// <summary>
    /// ほかのユーザーの種目では記録を追加できないこと
    /// </summary>
    [Fact]
    public async Task Create_OtherUsersExercise_ReturnsNull()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(userId: UserA);

        // Act（実行）
        using WorkoutDbContext db = CreateDbContext();
        RecordDetailResponse? created = await new RecordService(db).CreateAsync(UserB,
            new CreateRecordRequest { Date = Day, ExerciseId = exercise.Id });

        // Assert（検証）
        Assert.Null(created);
        Assert.Equal(0, await db.WorkoutRecords.CountAsync());
    }

    /// <summary>
    /// ほかのユーザーの記録は一覧・詳細に出ず、削除もできないこと
    /// </summary>
    [Fact]
    public async Task OtherUsersRecord_IsHiddenAndCannotBeDeleted()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(userId: UserA);
        RecordDetailResponse record = await CreateRecordAsync(Day, exercise.Id, UserA);
        using WorkoutDbContext db = CreateDbContext();
        var service = new RecordService(db);

        // Act（実行）
        IReadOnlyList<RecordSummaryResponse> list = await service.GetListByDateAsync(UserB, Day);
        RecordDetailResponse? found = await service.GetByIdAsync(UserB, record.Id);
        bool deleted = await service.DeleteAsync(UserB, record.Id);

        // Assert（検証）
        Assert.Empty(list);
        Assert.Null(found);
        Assert.False(deleted);
        Assert.Equal(1, await db.WorkoutRecords.CountAsync());
    }

    #endregion
}
