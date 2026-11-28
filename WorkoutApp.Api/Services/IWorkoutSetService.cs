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
    /// <returns>すべてのトレーニング記録</returns>
    Task<IReadOnlyList<WorkoutSet>> GetAllAsync();

    /// <summary>
    /// 指定IDのトレーニング記録を取得
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>指定IDのトレーニング記録。存在しない場合はnull</returns>
    Task<WorkoutSet?> GetByIdAsync(int id);

    /// <summary>
    /// トレーニング記録を登録
    /// </summary>
    /// <param name="request">登録内容</param>
    /// <returns>IDが振られた登録済みの記録</returns>
    Task<WorkoutSet> CreateAsync(CreateWorkoutSetRequest request);

    /// <summary>
    /// 指定IDのトレーニング記録を更新
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <param name="request">更新内容</param>
    /// <returns>更新後の記録。存在しない場合はnull</returns>
    Task<WorkoutSet?> UpdateAsync(int id, UpdateWorkoutSetRequest request);

    /// <summary>
    /// 指定IDのトレーニング記録を削除
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>削除できた場合はtrue。存在しない場合はfalse</returns>
    Task<bool> DeleteAsync(int id);

}