using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Api.Services;

/// <summary>
/// 記録の更新結果
/// </summary>
public enum UpdateRecordResult
{
    /// <summary>
    /// 更新できた
    /// </summary>
    Updated,

    /// <summary>
    /// 記録が見つからない
    /// </summary>
    NotFound,

    /// <summary>
    /// 自重以外の種目なのに、重量が空のセットがある
    /// </summary>
    WeightRequired,
}

/// <summary>
/// 記録（とセット）の管理機能
/// ※記録の一覧・詳細では、削除済みの種目を使った記録も表示する
/// ※記録は種目をたどってユーザーが決まる。ほかのユーザーの記録は「ないもの」として扱う
/// </summary>
public interface IRecordService
{
    /// <summary>
    /// その日の記録一覧を取得（登録順）
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="date">日付</param>
    /// <returns>記録の一覧</returns>
    Task<IReadOnlyList<RecordSummaryResponse>> GetListByDateAsync(string userId, DateOnly date);

    /// <summary>
    /// 記録を1件、セットと一緒に取得
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="id">記録ID</param>
    /// <returns>記録の詳細（なければ null）</returns>
    Task<RecordDetailResponse?> GetByIdAsync(string userId, int id);

    /// <summary>
    /// 種目から記録を追加（セットはその種目の前回の記録を引き継ぎ、初めてなら種目の初期値から作成）
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="request">日付と種目ID（入力チェック済み）</param>
    /// <returns>追加した記録の詳細（種目がない・削除済み・ほかのユーザーの種目なら null）</returns>
    Task<RecordDetailResponse?> CreateAsync(string userId, CreateRecordRequest request);

    /// <summary>
    /// 記録とセットをまとめて更新
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="id">記録ID</param>
    /// <param name="request">更新内容（入力チェック済み）</param>
    /// <returns>更新結果</returns>
    Task<UpdateRecordResult> UpdateAsync(string userId, int id, UpdateRecordRequest request);

    /// <summary>
    /// 記録を削除（セットも一緒に削除）
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="id">記録ID</param>
    /// <returns>削除できたら true（なければ false）</returns>
    Task<bool> DeleteAsync(string userId, int id);
}
