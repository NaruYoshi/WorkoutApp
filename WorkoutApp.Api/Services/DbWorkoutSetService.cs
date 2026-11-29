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
    public async Task<IReadOnlyList<WorkoutSet>> GetAllAsync()
    {
        // テーブルの全件を取得
        return await db.WorkoutSets.ToListAsync();
    }

    /// <inheritdoc />
    public async Task<WorkoutSet?> GetByIdAsync(int id)
    {
        // IDが一致する記録を検索
        return await db.WorkoutSets.FirstOrDefaultAsync(s => s.Id == id);
    }

    /// <inheritdoc />
    public async Task<WorkoutSet> CreateAsync(CreateWorkoutSetRequest request)
    {
        // 記録を作成 (IDは0のまま渡し、DB側で採番)
        var set = new WorkoutSet(0, request.ExerciseName, request.Weight, request.Reps, request.PerformedOn ?? Today());

        // 追加してDBに保存 (保存後、set.Idに採番されたIDが入る)
        db.WorkoutSets.Add(set);
        await db.SaveChangesAsync();

        return set;
    }

    /// <inheritdoc />
    public async Task<WorkoutSet?> UpdateAsync(int id, UpdateWorkoutSetRequest request)
    {
        // 実施日を取得
        DateOnly performedOn = request.PerformedOn
            ?? throw new ArgumentException("実施日は必須です", nameof(request));

        // IDが一致する行を、DB上で直接更新 (戻り値は更新した件数)
        int updatedCount = await db.WorkoutSets
            .Where(s => s.Id == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(s => s.ExerciseName, request.ExerciseName)
                .SetProperty(s => s.Weight, request.Weight)
                .SetProperty(s => s.Reps, request.Reps)
                .SetProperty(s => s.PerformedOn, performedOn));
        
        // 更新件数が0件の場合は、該当する記録なしで処理を終了
        if (updatedCount == 0)
        {
            return null;
        }

        // 更新後の記録を作成して返却
        return new WorkoutSet(id, request.ExerciseName, request.Weight, request.Reps, performedOn);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int id)
    {
        // IDが一致する行を、DB上で直接削除 (戻り値は削除した件数)
        int deletedCount = await db.WorkoutSets
            .Where(s => s.Id == id)
            .ExecuteDeleteAsync();
        
        // 1件以上削除できた場合は成功
        return deletedCount > 0;
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 今日の日付を取得
    /// </summary>
    /// <returns>今日の日付</returns>
    private static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.Today);
    }

    #endregion
}