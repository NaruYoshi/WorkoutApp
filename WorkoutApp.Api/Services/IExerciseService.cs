using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Api.Services;

/// <summary>
/// 種目の管理機能
/// ※削除済み（論理削除）の種目と、ほかのユーザーの種目は、どのメソッドでも「ないもの」として扱う
/// </summary>
public interface IExerciseService
{
    /// <summary>
    /// 種目の一覧を取得（削除済みを除く、登録順）
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="category">絞り込む区分（null なら全区分）</param>
    /// <returns>種目の一覧</returns>
    Task<IReadOnlyList<ExerciseResponse>> GetListAsync(string userId, Category? category);

    /// <summary>
    /// 種目を1件取得
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="id">種目ID</param>
    /// <returns>種目（ない・削除済みなら null）</returns>
    Task<ExerciseResponse?> GetByIdAsync(string userId, int id);

    /// <summary>
    /// 種目を登録
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID（種目の持ち主になる）</param>
    /// <param name="request">登録内容（入力チェック済み）</param>
    /// <returns>登録した種目</returns>
    Task<ExerciseResponse> CreateAsync(string userId, SaveExerciseRequest request);

    /// <summary>
    /// 種目を更新
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="id">種目ID</param>
    /// <param name="request">更新内容（入力チェック済み）</param>
    /// <returns>更新できたら true（ない・削除済みなら false）</returns>
    Task<bool> UpdateAsync(string userId, int id, SaveExerciseRequest request);

    /// <summary>
    /// 種目を削除（論理削除）
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="id">種目ID</param>
    /// <returns>削除できたら true（ない・削除済みなら false）</returns>
    Task<bool> DeleteAsync(string userId, int id);
}
