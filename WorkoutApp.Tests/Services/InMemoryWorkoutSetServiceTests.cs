using WorkoutApp.Api.Models;
using WorkoutApp.Api.Services;

namespace WorkoutApp.Tests.Services;

/// <summary>
/// InMemoryWorkoutSetService のテスト
/// </summary>
public class InMemoryWorkoutSetServiceTests
{
    #region 登録

    /// <summary>
    /// 登録すると、IDが1から順に振られること
    /// </summary>
    [Fact]
    public void TestCreate()
    {
        // Arrange（準備）
        var service = new InMemoryWorkoutSetService();

        // Act（実行）
        WorkoutSet first = service.Create(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));
        WorkoutSet second = service.Create(new CreateWorkoutSetRequest("スクワット", 80, 5));

        // Assert（検証）
        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
    }

    #endregion

    #region 取得

    /// <summary>
    /// 存在しないIDを指定すると、nullが返ること
    /// </summary>
    [Fact]
    public void TestGetbyId()
    {
        // Arrange (準備)
        var service = new InMemoryWorkoutSetService();
        service.Create(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));

        // Act (実行)
        WorkoutSet? result = service.GetById(99);

        // Assert (検証)
        Assert.Null(result);
    }

    #endregion

    #region 更新

    /// <summary>
    /// 存在するIDを指定すると、値が更新されること
    /// </summary>
    [Fact]
    public void Update_存在するIDの場合は値が更新される()
    {
        // Arrange（準備）
        var service = new InMemoryWorkoutSetService();
        WorkoutSet created = service.Create(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));

        // Act（実行）
        WorkoutSet? updated = service.Update(created.Id, new UpdateWorkoutSetRequest("ベンチプレス", 70, 8));

        // Assert（検証）
        // 戻り値が更新後の値になっていること
        Assert.NotNull(updated);
        Assert.Equal(70, updated.Weight);
        Assert.Equal(8, updated.Reps);

        // 改めて取得しても、更新後の値になっていること
        WorkoutSet? fetched = service.GetById(created.Id);
        Assert.Equal(updated, fetched);
    }

    #endregion

     #region 削除

    /// <summary>
    /// 削除すると、その記録が取得できなくなること
    /// </summary>
    [Fact]
    public void Delete_削除すると取得できなくなる()
    {
        // Arrange（準備）
        var service = new InMemoryWorkoutSetService();
        WorkoutSet created = service.Create(new CreateWorkoutSetRequest("ベンチプレス", 60, 10));

        // Act（実行）
        bool deleted = service.Delete(created.Id);

        // Assert（検証）
        Assert.True(deleted);
        Assert.Null(service.GetById(created.Id));
    }

    #endregion
}