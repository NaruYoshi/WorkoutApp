using WorkoutApp.Api.Data;
using WorkoutApp.Api.Models;

namespace WorkoutApp.Api.Services;

/// <summary>
/// DBでトレーニング記録を管理するクラス
/// </summary>
/// <param name="db">トレーニング記録DBへのアクセス (DIで自動的に渡される)</param>
public class DbWorkoutSetService(WorkoutDbContext db) : IWorkoutSetService
{
    #region 公開メソッド

    /// <inheritdoc />
    public IReadOnlyList<WorkoutSet> GetAll()
    {
        // テーブルの全権を取得
        return db.WorkoutSets.ToList();
    }

    /// <inheritdoc />
    public WorkoutSet? GetById(int id)
    {
        // IDが一致する記録を検索
        return db.WorkoutSets.FirstOrDefault(s => s.Id == id);
    }

    /// <inheritdoc />
    public WorkoutSet Create(CreateWorkoutSetRequest request)
    {
        // 記録を作成 (IDは0のまま渡し、DB側で採番)
        var set = new WorkoutSet(0, request.ExerciseName, request.Weight, request.Reps);

        // 追加してDBに保存 (保存後、set.Idに採番されたIDが入る)
        db.WorkoutSets.Add(set);
        db.SaveChanges();

        return set;
    }

    #endregion
}