using System.Net.Http.Json;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Web.Services;

/// <summary>
/// 種目APIの呼び出し（/api/exercises）
/// </summary>
/// <param name="http">APIにつながる HttpClient（DIで自動的に渡される）</param>
/// <param name="logger">ログ出力先（DIで自動的に渡される）</param>
public class ExerciseApiClient(HttpClient http, ILogger<ExerciseApiClient> logger) : ApiClientBase(http, logger)
{
    #region 公開メソッド

    /// <summary>
    /// 区分の種目一覧を取得
    /// </summary>
    /// <param name="category">区分</param>
    /// <returns>種目の一覧</returns>
    public Task<ApiResult<List<ExerciseResponse>>> GetListAsync(Category category)
    {
        return SendAsync<List<ExerciseResponse>>(() => Http.GetAsync($"api/exercises?category={category}"), "種目一覧の取得");
    }

    /// <summary>
    /// 種目を1件取得
    /// </summary>
    /// <param name="id">種目ID</param>
    /// <returns>種目</returns>
    public Task<ApiResult<ExerciseResponse>> GetAsync(int id)
    {
        return SendAsync<ExerciseResponse>(() => Http.GetAsync($"api/exercises/{id}"), "種目の取得");
    }

    /// <summary>
    /// 種目を登録
    /// </summary>
    /// <param name="request">登録内容</param>
    /// <returns>登録した種目</returns>
    public Task<ApiResult<ExerciseResponse>> CreateAsync(SaveExerciseRequest request)
    {
        return SendAsync<ExerciseResponse>(() => Http.PostAsJsonAsync("api/exercises", request), "種目の登録");
    }

    /// <summary>
    /// 種目を更新
    /// </summary>
    /// <param name="id">種目ID</param>
    /// <param name="request">更新内容</param>
    /// <returns>呼び出し結果</returns>
    public Task<ApiResult> UpdateAsync(int id, SaveExerciseRequest request)
    {
        return SendAsync(() => Http.PutAsJsonAsync($"api/exercises/{id}", request), "種目の更新");
    }

    /// <summary>
    /// 種目を削除
    /// </summary>
    /// <param name="id">種目ID</param>
    /// <returns>呼び出し結果</returns>
    public Task<ApiResult> DeleteAsync(int id)
    {
        return SendAsync(() => Http.DeleteAsync($"api/exercises/{id}"), "種目の削除");
    }

    #endregion
}
