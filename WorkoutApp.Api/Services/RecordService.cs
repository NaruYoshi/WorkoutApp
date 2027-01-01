using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Entities;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Api.Services;

/// <summary>
/// DBで記録（とセット）を管理するクラス
/// ※1回の操作は1回の SaveChangesAsync で保存（記録とセットが片方だけ保存されることを防止）
/// </summary>
/// <param name="db">トレーニング記録DBへのアクセス (DIで自動的に渡される)</param>
public class RecordService(WorkoutDbContext db) : IRecordService
{
    #region 公開メソッド

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecordSummaryResponse>> GetListByDateAsync(string userId, DateOnly date)
    {
        // ログイン中のユーザーの、その日の記録を登録順（ID順）で取得
        // ※種目名・区分・部位は種目からたどる（削除済みの種目でも除外しない）
        return await db.WorkoutRecords
            .Where(r => r.Date == date && r.Exercise.UserId == userId)
            .OrderBy(r => r.Id)
            .Select(r => new RecordSummaryResponse(
                r.Id,
                r.Exercise.Name,
                r.Exercise.Category,
                r.Exercise.BodyPart,
                r.Sets.Count))
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<RecordDetailResponse?> GetByIdAsync(string userId, int id)
    {
        // 記録を種目・セットと一緒に取得
        WorkoutRecord? record = await db.WorkoutRecords
            .AsNoTracking()
            .Include(r => r.Exercise)
            .Include(r => r.Sets)
            .FirstOrDefaultAsync(r => r.Id == id && r.Exercise.UserId == userId);

        return record is null ? null : ToDetailResponse(record);
    }

    /// <inheritdoc />
    public async Task<RecordDetailResponse?> CreateAsync(string userId, CreateRecordRequest request)
    {
        // ログイン中のユーザーの種目を初期値のセットと一緒に取得（ない・削除済みなら追加しない）
        Exercise? exercise = await db.Exercises
            .Include(e => e.DefaultSets)
            .FirstOrDefaultAsync(e => e.Id == request.ExerciseId && e.UserId == userId && !e.IsDeleted);
        if (exercise is null)
        {
            return null;
        }

        // その種目で最後に登録した記録のセットを取得（初めての種目なら null）
        // ※「最後」は登録順（ID が一番大きいもの）。過去の日付に追加した記録も含む
        List<WorkoutRecordSet>? lastSets = await db.WorkoutRecords
            .Where(r => r.ExerciseId == exercise.Id)
            .OrderByDescending(r => r.Id)
            .Select(r => r.Sets)
            .FirstOrDefaultAsync();

        // 記録を作成（URLは種目のURLを初期値にし、メモは空）
        // ※セットは前回の記録をそのまま引き継ぎ、初めての種目なら種目の初期値を使う
        IEnumerable<ISetRow> sourceSets = lastSets is { Count: > 0 } ? lastSets : exercise.DefaultSets;
        var record = new WorkoutRecord
        {
            Date = request.Date!.Value,
            ExerciseId = exercise.Id,
            Exercise = exercise,
            Url = exercise.Url,
            Memo = null,
            Sets = SetSync.Copy<WorkoutRecordSet>(sourceSets),
        };

        // 記録とセットを1回で保存
        db.WorkoutRecords.Add(record);
        await db.SaveChangesAsync();

        return ToDetailResponse(record);
    }

    /// <inheritdoc />
    public async Task<UpdateRecordResult> UpdateAsync(string userId, int id, UpdateRecordRequest request)
    {
        // 記録をセット・種目と一緒に取得（なければ終了）
        WorkoutRecord? record = await db.WorkoutRecords
            .Include(r => r.Exercise)
            .Include(r => r.Sets)
            .FirstOrDefaultAsync(r => r.Id == id && r.Exercise.UserId == userId);
        if (record is null)
        {
            return UpdateRecordResult.NotFound;
        }

        // 種目の区分が自重以外で、重量が空のセットがあればエラー
        // ※リクエストに区分がないため、ここで種目の区分を見て確認
        if (request.HasMissingWeight(record.Exercise.Category))
        {
            return UpdateRecordResult.WeightRequired;
        }

        // URLとメモを更新（空欄は null）
        record.Url = TextUtil.EmptyToNull(request.Url);
        record.Memo = TextUtil.EmptyToNull(request.Memo);

        // セットを SetNumber で突き合わせて、更新・追加・削除
        SetSync.Apply(record.Sets, request.Sets, removed => db.WorkoutRecordSets.Remove(removed));

        // 記録とセットの変更を1回で保存
        await db.SaveChangesAsync();

        return UpdateRecordResult.Updated;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string userId, int id)
    {
        // 記録の行を削除（セットは Cascade で一緒に消える）
        int deletedCount = await db.WorkoutRecords
            .Where(r => r.Id == id && r.Exercise.UserId == userId)
            .ExecuteDeleteAsync();

        // 1件以上削除できた場合は成功
        return deletedCount > 0;
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 記録を詳細の形に変換
    /// </summary>
    /// <param name="record">記録（種目・セットを読み込み済み）</param>
    /// <returns>APIが返す形の記録の詳細</returns>
    private static RecordDetailResponse ToDetailResponse(WorkoutRecord record)
    {
        return new RecordDetailResponse(
            record.Id,
            record.Date,
            record.ExerciseId,
            record.Exercise.Name,
            record.Exercise.Category,
            record.Exercise.BodyPart,
            record.Url,
            record.Memo,
            record.Exercise.Memo,
            SetSync.ToResponses(record.Sets));
    }

    #endregion
}
