using WorkoutApp.Api.Models;

namespace WorkoutApp.Api.Services;

/// <summary>
/// トレーニング記録の管理機能インターフェース
/// </summary>
public interface IWorkoutSetService
{
    /// <summary>
    /// トレーニング記録の一覧を取得
    /// </summary>
    /// <returns></returns>
    IReadOnlyList<WorkoutSet> GetAll();

    /// <summary>
    /// 指定IDのトレーニング記録を取得
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>指定IDのトレーニング記録。存在しない場合はnull</returns>
    WorkoutSet? GetById(int id);

    /// <summary>
    /// トレーニング記録を登録
    /// </summary>
    /// <param name="request">登録内容</param>
    /// <returns>IDが振られた登録済みの記録</returns>
    WorkoutSet Create(CreateWorkoutSetRequest request);

}