using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Entities;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Api.Services;

/// <summary>
/// DBで種目を管理するクラス
/// ※HasQueryFilter は使わず、削除済みの除外はこのクラスの中で Where を書いて行う
/// </summary>
/// <param name="db">トレーニング記録DBへのアクセス (DIで自動的に渡される)</param>
public class ExerciseService(WorkoutDbContext db) : IExerciseService
{
    #region 公開メソッド

    /// <inheritdoc />
    public async Task<IReadOnlyList<ExerciseResponse>> GetListAsync(string userId, Category? category)
    {
        // ログイン中のユーザーの、削除済みを除いた種目（初期値のセットも一緒に読み込む）
        IQueryable<Exercise> query = db.Exercises
            .AsNoTracking()
            .Include(e => e.DefaultSets)
            .Where(e => e.UserId == userId && !e.IsDeleted);

        // 区分の指定があれば絞り込み
        if (category is not null)
        {
            query = query.Where(e => e.Category == category);
        }

        // 登録順（ID順）で取得し、返す形に変換
        List<Exercise> exercises = await query.OrderBy(e => e.Id).ToListAsync();
        return exercises.Select(ToResponse).ToList();
    }

    /// <inheritdoc />
    public async Task<ExerciseResponse?> GetByIdAsync(string userId, int id)
    {
        // IDが一致する、削除されていない種目を検索
        Exercise? exercise = await FindActiveAsync(userId, id);
        return exercise is null ? null : ToResponse(exercise);
    }

    /// <inheritdoc />
    public async Task<ExerciseResponse> CreateAsync(string userId, SaveExerciseRequest request)
    {
        // 入力内容を種目に詰めて追加（持ち主はログイン中のユーザー）
        var exercise = new Exercise { UserId = userId };
        Apply(exercise, request);
        db.Exercises.Add(exercise);

        // 種目と初期値のセットを1回で保存（保存後、exercise.Id に採番されたIDが入る）
        await db.SaveChangesAsync();

        return ToResponse(exercise);
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(string userId, int id, SaveExerciseRequest request)
    {
        // 更新対象を取得（ない・削除済みなら終了）
        Exercise? exercise = await FindActiveAsync(userId, id);
        if (exercise is null)
        {
            return false;
        }

        // 入力内容で上書きして保存
        // ※記録は種目を ExerciseId でたどるため、過去の記録の種目名・部位の表示も一緒に変わる
        Apply(exercise, request);
        await db.SaveChangesAsync();

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string userId, int id)
    {
        // 行は消さず、削除済みの印だけ付ける（過去の記録からたどれるようにするため）
        int updatedCount = await db.Exercises
            .Where(e => e.Id == id && e.UserId == userId && !e.IsDeleted)
            .ExecuteUpdateAsync(setters => setters.SetProperty(e => e.IsDeleted, true));

        // 1件以上更新できた場合は成功
        return updatedCount > 0;
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// ログイン中のユーザーの削除されていない種目を、初期値のセットと一緒にIDで検索
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="id">種目ID</param>
    /// <returns>種目（ない・削除済みなら null）</returns>
    private Task<Exercise?> FindActiveAsync(string userId, int id)
    {
        return db.Exercises
            .Include(e => e.DefaultSets)
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId && !e.IsDeleted);
    }

    /// <summary>
    /// 入力内容を種目に反映
    /// </summary>
    /// <param name="exercise">反映先の種目（更新のときは初期値のセットを読み込み済み）</param>
    /// <param name="request">入力内容（入力チェック済みのため、必須項目は null でない）</param>
    private void Apply(Exercise exercise, SaveExerciseRequest request)
    {
        exercise.Name = request.Name.Trim();
        exercise.Category = request.Category!.Value;
        exercise.BodyPart = request.BodyPart!.Value;

        // 空欄の任意項目は null で保存
        exercise.Url = TextUtil.EmptyToNull(request.Url);
        exercise.Memo = TextUtil.EmptyToNull(request.Memo);

        // 初期値のセットを SetNumber で突き合わせて、更新・追加・削除
        SetSync.Apply(exercise.DefaultSets, request.DefaultSets, removed => db.ExerciseDefaultSets.Remove(removed));
    }

    /// <summary>
    /// 種目を返す形に変換
    /// </summary>
    /// <param name="exercise">種目（初期値のセットを読み込み済み）</param>
    /// <returns>APIが返す形の種目</returns>
    private static ExerciseResponse ToResponse(Exercise exercise)
    {
        return new ExerciseResponse(
            exercise.Id,
            exercise.Name,
            exercise.Category,
            exercise.BodyPart,
            exercise.Url,
            exercise.Memo,
            SetSync.ToResponses(exercise.DefaultSets));
    }

    #endregion
}
