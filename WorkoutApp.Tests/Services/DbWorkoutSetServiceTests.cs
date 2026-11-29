using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Models;
using WorkoutApp.Api.Services;

namespace WorkoutApp.Tests.Services;

/// <summary>
/// DbWorkoutSetService のテスト
/// ※テストごとにメモリ上のSQLite DBを作成し、本物のDBファイルには影響させない
/// </summary>
public class DbWorkoutSetServiceTests : IDisposable
{
    #region フィールド

    /// <summary>
    /// メモリ上のSQLite DBへの接続（接続を閉じるとDBが消えるため、テスト中は開いたまま保持）
    /// </summary>
    private readonly SqliteConnection _connection;

    #endregion

    #region 準備・後片付け

    /// <summary>
    /// テストごとの準備（xUnitはテストのたびにこのクラスを新しく作成）
    /// </summary>
    public DbWorkoutSetServiceTests()
    {
        // メモリ上のSQLite DBを作成して接続
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        // テーブルを作成
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }

    /// <summary>
    /// テストごとの後片付け（接続を閉じてDBを破棄）
    /// </summary>
    public void Dispose()
    {
        _connection.Dispose();
    }

    /// <summary>
    /// メモリ上のDBにつながるDbContextを作成
    /// </summary>
    /// <returns>新しいDbContext</returns>
    private WorkoutDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<WorkoutDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new WorkoutDbContext(options);
    }

    #endregion

    #region 登録

    /// <summary>
    /// 登録すると、IDが1から順に振られること
    /// </summary>
    [Fact]
    public async Task TestCreate()
    {
        // Arrange（準備）
        using var db = CreateDbContext();
        var service = new DbWorkoutSetService(db);

        // Act（実行）
        WorkoutSet first = await service.CreateAsync(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));
        WorkoutSet second = await service.CreateAsync(new CreateWorkoutSetRequest("スクワット", 80, 5));

        // Assert（検証）
        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
    }

    /// <summary>
    /// 実施日を指定して登録すると、その日付で保存されること
    /// </summary>
    [Fact]
    public async Task CreateSaveDate()
    {
        // Arrange（準備）
        using var db = CreateDbContext();
        var service = new DbWorkoutSetService(db);
        var performedOn = new DateOnly(2026, 11, 25);

        // Act（実行）
        WorkoutSet created = await service.CreateAsync(new CreateWorkoutSetRequest("ベンチプレス", 60, 10, performedOn));

        // Assert（検証）
        Assert.Equal(performedOn, created.PerformedOn);
    }

    /// <summary>
    /// 実施日を省略して登録すると、今日の日付で保存されること
    /// </summary>
    [Fact]
    public async Task CreateUseToday()
    {
        // Arrange（準備）
        using var db = CreateDbContext();
        var service = new DbWorkoutSetService(db);

        // Act（実行）
        WorkoutSet created = await service.CreateAsync(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));

        // Assert（検証）
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today), created.PerformedOn);
    }

    #endregion

    #region 取得

    /// <summary>
    /// 存在しないIDを指定すると、nullが返ること
    /// </summary>
    [Fact]
    public async Task TestGetById()
    {
        // Arrange（準備）
        using var db = CreateDbContext();
        var service = new DbWorkoutSetService(db);
        await service.CreateAsync(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));

        // Act（実行）
        WorkoutSet? result = await service.GetByIdAsync(99);

        // Assert（検証）
        Assert.Null(result);
    }

    #endregion

    #region 更新

    /// <summary>
    /// 存在するIDを指定すると、値が更新されること
    /// </summary>
    [Fact]
    public async Task TestUpdate()
    {
        // Arrange（準備）
        using var db = CreateDbContext();
        var service = new DbWorkoutSetService(db);
        WorkoutSet created = await service.CreateAsync(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));

        // Act（実行）
        WorkoutSet? updated = await service.UpdateAsync(created.Id, new UpdateWorkoutSetRequest("ベンチプレス", 70, 8, new DateOnly(2026, 11, 26)));

        // Assert（検証）
        // 戻り値が更新後の値になっていること
        Assert.NotNull(updated);
        Assert.Equal(70, updated.Weight);
        Assert.Equal(8, updated.Reps);
        Assert.Equal(new DateOnly(2026, 11, 26), updated.PerformedOn);

        // 別のDbContextで取り直しても、更新後の値になっていること（DBに反映されているか）
        using var verifyDb = CreateDbContext();
        WorkoutSet? fetched = await new DbWorkoutSetService(verifyDb).GetByIdAsync(created.Id);
        Assert.Equal(updated, fetched);
    }

    #endregion

    #region 削除

    /// <summary>
    /// 削除すると、その記録が取得できなくなること
    /// </summary>
    [Fact]
    public async Task TestDelete()
    {
        // Arrange（準備）
        using var db = CreateDbContext();
        var service = new DbWorkoutSetService(db);
        WorkoutSet created = await service.CreateAsync(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));

        // Act（実行）
        bool deleted = await service.DeleteAsync(created.Id);

        // Assert（検証）
        Assert.True(deleted);

        // 別のDbContextで取り直すと、見つからないこと（DBから消えているか）
        using var verifyDb = CreateDbContext();
        Assert.Null(await new DbWorkoutSetService(verifyDb).GetByIdAsync(created.Id));
    }

    #endregion
}