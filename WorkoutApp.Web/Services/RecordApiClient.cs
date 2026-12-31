using System.Net.Http.Json;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Web.Services;

/// <summary>
/// 記録APIの呼び出し（/api/records）
/// </summary>
/// <param name="http">APIにつながる HttpClient（DIで自動的に渡される）</param>
/// <param name="logger">ログ出力先（DIで自動的に渡される）</param>
public class RecordApiClient(HttpClient http, ILogger<RecordApiClient> logger) : ApiClientBase(http, logger)
{
    #region 公開メソッド

    /// <summary>
    /// その日の記録一覧を取得
    /// </summary>
    /// <param name="date">日付</param>
    /// <returns>記録の一覧</returns>
    public Task<ApiResult<List<RecordSummaryResponse>>> GetListAsync(DateOnly date)
    {
        return SendAsync<List<RecordSummaryResponse>>(() => Http.GetAsync($"api/records?date={PageQuery.Format(date)}"), "記録一覧の取得");
    }

    /// <summary>
    /// 記録を1件取得
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>記録の詳細</returns>
    public Task<ApiResult<RecordDetailResponse>> GetAsync(int id)
    {
        return SendAsync<RecordDetailResponse>(() => Http.GetAsync($"api/records/{id}"), "記録の取得");
    }

    /// <summary>
    /// 種目から記録を追加
    /// </summary>
    /// <param name="request">日付と種目ID</param>
    /// <returns>追加した記録の詳細</returns>
    public Task<ApiResult<RecordDetailResponse>> CreateAsync(CreateRecordRequest request)
    {
        return SendAsync<RecordDetailResponse>(() => Http.PostAsJsonAsync("api/records", request), "記録の追加");
    }

    /// <summary>
    /// 記録とセットをまとめて更新
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <param name="request">更新内容</param>
    /// <returns>呼び出し結果</returns>
    public Task<ApiResult> UpdateAsync(int id, UpdateRecordRequest request)
    {
        return SendAsync(() => Http.PutAsJsonAsync($"api/records/{id}", request), "記録の更新");
    }

    /// <summary>
    /// 記録を削除
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>呼び出し結果</returns>
    public Task<ApiResult> DeleteAsync(int id)
    {
        return SendAsync(() => Http.DeleteAsync($"api/records/{id}"), "記録の削除");
    }

    #endregion
}
