using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Services;

/// <summary>
/// サービスのテストの共通処理
/// ※テストごとにメモリ上のSQLite DBを作成し、本物のDBファイルには影響させない
/// </summary>
public abstract class SqliteServiceTestBase : IDisposable
{
    #region 定数

    /// <summary>
    /// テスト用のユーザーA（通常はこのユーザーで操作）
    /// </summary>
    protected const string UserA = "user-a";

    /// <summary>
    /// テスト用のユーザーB（ほかのユーザーのデータが見えないことの確認用）
    /// </summary>
    protected const string UserB = "user-b";

    #endregion

    #region フィールド

    /// <summary>
    /// メモリ上のSQLite DBへの接続（接続を閉じるとDBが消えるため、テスト中は開いたまま保持）
    /// </summary>
    private readonly SqliteConnection _connection;

    #endregion

    #region 準備・後片付け

    /// <summary>
    /// テストごとの準備（xUnitはテストのたびにクラスを新しく作成）
    /// </summary>
    protected SqliteServiceTestBase()
    {
        // メモリ上のSQLite DBを作成して接続
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        // テーブルを作成
        using WorkoutDbContext db = CreateDbContext();
        db.Database.EnsureCreated();

        // テスト用のユーザーを登録（種目の UserId は AspNetUsers への外部キーのため）
        db.Users.AddRange(
            new IdentityUser { Id = UserA, UserName = "a@example.com", Email = "a@example.com" },
            new IdentityUser { Id = UserB, UserName = "b@example.com", Email = "b@example.com" });
        db.SaveChanges();
    }

    /// <summary>
    /// テストごとの後片付け（接続を閉じてDBを破棄）
    /// </summary>
    public void Dispose()
    {
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }

    #endregion

    #region 共通メソッド

    /// <summary>
    /// メモリ上のDBにつながるDbContextを作成
    /// ※登録と確認で別の DbContext を使い、本当にDBに保存されたかを確かめる
    /// </summary>
    /// <returns>新しいDbContext</returns>
    protected WorkoutDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<WorkoutDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new WorkoutDbContext(options);
    }

    /// <summary>
    /// 種目を登録（テストの下準備）
    /// </summary>
    /// <param name="name">種目名</param>
    /// <param name="category">区分</param>
    /// <param name="bodyPart">部位</param>
    /// <param name="setCount">セット数</param>
    /// <param name="weight">重量</param>
    /// <param name="reps">回数</param>
    /// <param name="url">参考URL</param>
    /// <param name="userId">持ち主のユーザーID</param>
    /// <returns>登録した種目</returns>
    protected async Task<ExerciseResponse> CreateExerciseAsync(
        string name = "ベンチプレス",
        Category category = Category.Free,
        BodyPart bodyPart = BodyPart.Chest,
        int setCount = 3,
        double? weight = 60,
        int reps = 10,
        string? url = null,
        string userId = UserA)
    {
        using WorkoutDbContext db = CreateDbContext();
        return await new ExerciseService(db).CreateAsync(userId, new SaveExerciseRequest
        {
            Name = name,
            Category = category,
            BodyPart = bodyPart,
            DefaultSets = TestSets.Create(setCount, reps, weight),
            Url = url,
        });
    }

    /// <summary>
    /// 記録を追加（テストの下準備）
    /// </summary>
    /// <param name="date">実施日</param>
    /// <param name="exerciseId">種目ID</param>
    /// <param name="userId">操作するユーザーID</param>
    /// <returns>追加した記録の詳細</returns>
    protected async Task<RecordDetailResponse> CreateRecordAsync(DateOnly date, int exerciseId, string userId = UserA)
    {
        using WorkoutDbContext db = CreateDbContext();
        RecordDetailResponse? record = await new RecordService(db).CreateAsync(userId,
            new CreateRecordRequest { Date = date, ExerciseId = exerciseId });

        // 下準備の失敗はテスト対象の失敗と区別できるよう、ここで止める
        return record ?? throw new InvalidOperationException("テストの下準備で記録を追加できませんでした");
    }

    #endregion
}
