using Microsoft.EntityFrameworkCore;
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
        // テーブルの全件を取得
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

    /// <inheritdoc />
    public WorkoutSet? Update(int id, UpdateWorkoutSetRequest request)
    {
        // IDが一致する行を、DB上で直接更新 (戻り値は更新した件数)
        int updatedCount = db.WorkoutSets
            .Where(s => s.Id == id)
            .ExecuteUpdate(setters => setters
                .SetProperty(s => s.ExerciseName, request.ExerciseName)
                .SetProperty(s => s.Weight, request.Weight)
                .SetProperty(s => s.Reps, request.Reps));
        
        // 更新件数が0件の場合は、該当する記録なしで処理を終了
        if (updatedCount == 0)
        {
            return null;
        }

        // 更新後の記録を作成して返却
        return new WorkoutSet(id, request.ExerciseName, request.Weight, request.Reps);
    }

    /// <inheritdoc />
    public bool Delete(int id)
    {
        // IDが一致する行を、DB上で直接削除 (戻り値は削除した件数)
        int deletedCount = db.WorkoutSets
            .Where(s => s.Id == id)
            .ExecuteDelete();
        
        // 1件以上削除できた場合は成功
        return deletedCount > 0;
    }

    #endregion
}