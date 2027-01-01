using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WorkoutApp.Web.Services;

/// <summary>
/// API呼び出しの共通処理（通信・ステータスコードの判定・ログ出力）
/// ※画面には短いメッセージだけを出し、詳しい内容はログ（ブラウザの開発者ツール）に出す
/// </summary>
/// <param name="http">APIにつながる HttpClient（DIで自動的に渡される）</param>
/// <param name="logger">ログ出力先</param>
public abstract class ApiClientBase(HttpClient http, ILogger logger)
{
    #region プロパティ

    /// <summary>
    /// APIにつながる HttpClient
    /// </summary>
    protected HttpClient Http { get; } = http;

    #endregion

    #region 共通メソッド

    /// <summary>
    /// データを受け取るAPIを呼び出す（GET・POST）
    /// </summary>
    /// <typeparam name="T">成功時に受け取るデータの型</typeparam>
    /// <param name="send">リクエストを送る処理</param>
    /// <param name="operation">ログに出す操作名（例：種目の取得）</param>
    /// <returns>呼び出し結果</returns>
    protected async Task<ApiResult<T>> SendAsync<T>(Func<Task<HttpResponseMessage>> send, string operation)
    {
        try
        {
            using HttpResponseMessage response = await send();

            // 成功ならJSONを読み取って返す
            if (response.IsSuccessStatusCode)
            {
                T? value = await response.Content.ReadFromJsonAsync<T>();
                return new ApiResult<T> { Status = ApiStatus.Success, Value = value };
            }

            // 失敗はステータスコードに応じて結果を作成
            ApiResult failure = await CreateFailureAsync(response, operation);
            return new ApiResult<T> { Status = failure.Status, Errors = failure.Errors };
        }
        catch (HttpRequestException ex)
        {
            // APIが起動していない場合など、通信自体の失敗
            logger.LogError(ex, "{Operation}で通信に失敗", operation);
            return new ApiResult<T> { Status = ApiStatus.NetworkError };
        }
    }

    /// <summary>
    /// データを受け取らないAPIを呼び出す（PUT・DELETE）
    /// </summary>
    /// <param name="send">リクエストを送る処理</param>
    /// <param name="operation">ログに出す操作名（例：種目の削除）</param>
    /// <returns>呼び出し結果</returns>
    protected async Task<ApiResult> SendAsync(Func<Task<HttpResponseMessage>> send, string operation)
    {
        try
        {
            using HttpResponseMessage response = await send();

            return response.IsSuccessStatusCode
                ? new ApiResult { Status = ApiStatus.Success }
                : await CreateFailureAsync(response, operation);
        }
        catch (HttpRequestException ex)
        {
            // APIが起動していない場合など、通信自体の失敗
            logger.LogError(ex, "{Operation}で通信に失敗", operation);
            return new ApiResult { Status = ApiStatus.NetworkError };
        }
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 失敗したレスポンスから結果を作成し、ログを出力
    /// </summary>
    /// <param name="response">失敗したレスポンス</param>
    /// <param name="operation">ログに出す操作名</param>
    /// <returns>失敗の結果</returns>
    private async Task<ApiResult> CreateFailureAsync(HttpResponseMessage response, string operation)
    {
        switch (response.StatusCode)
        {
            case HttpStatusCode.NotFound:
                // 別の画面で削除された場合などに起こるため、警告として記録
                logger.LogWarning("{Operation}で対象が見つからない（404）", operation);
                return new ApiResult { Status = ApiStatus.NotFound };

            case HttpStatusCode.BadRequest:
                // 項目ごとのエラー文を ProblemDetails から取り出す
                logger.LogWarning("{Operation}で入力エラー（400）", operation);
                return new ApiResult
                {
                    Status = ApiStatus.ValidationError,
                    Errors = await ReadValidationErrorsAsync(response),
                };

            case HttpStatusCode.Unauthorized:
                // ログインが切れて取り直せなかった場合（画面はログイン画面へ移る）
                logger.LogWarning("{Operation}でログインが必要（401）", operation);
                return new ApiResult { Status = ApiStatus.Failed };

            default:
                logger.LogError("{Operation}に失敗（ステータスコード：{StatusCode}）", operation, (int)response.StatusCode);
                return new ApiResult { Status = ApiStatus.Failed };
        }
    }

    /// <summary>
    /// 400 の ProblemDetails から項目ごとのエラー文を読み取る
    /// </summary>
    /// <param name="response">400 のレスポンス</param>
    /// <returns>項目名とエラー文の辞書（読めなければ空）</returns>
    private static async Task<IReadOnlyDictionary<string, string[]>> ReadValidationErrorsAsync(HttpResponseMessage response)
    {
        try
        {
            ValidationProblem? problem = await response.Content.ReadFromJsonAsync<ValidationProblem>();
            return problem?.Errors ?? new Dictionary<string, string[]>();
        }
        catch (JsonException)
        {
            // ProblemDetails 以外が返ってきた場合は、項目ごとのエラーなしとして扱う
            return new Dictionary<string, string[]>();
        }
    }

    #endregion

    #region 内部クラス

    /// <summary>
    /// 400 のときに API が返す ProblemDetails のうち、必要な部分だけを受け取る型
    /// </summary>
    /// <param name="Errors">項目名とエラー文の辞書</param>
    private sealed record ValidationProblem(Dictionary<string, string[]>? Errors);

    #endregion
}
