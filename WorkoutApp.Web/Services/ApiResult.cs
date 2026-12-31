namespace WorkoutApp.Web.Services;

/// <summary>
/// API呼び出しの結果の種類
/// </summary>
public enum ApiStatus
{
    /// <summary>
    /// 成功（2xx）
    /// </summary>
    Success,

    /// <summary>
    /// 入力エラー（400）
    /// </summary>
    ValidationError,

    /// <summary>
    /// データが見つからない（404）
    /// </summary>
    NotFound,

    /// <summary>
    /// APIに接続できない（API停止中・オフラインなど）
    /// </summary>
    NetworkError,

    /// <summary>
    /// その他の失敗（500など）
    /// </summary>
    Failed,
}

/// <summary>
/// API呼び出しの結果（返すデータがない操作用：更新・削除）
/// ※ページはこの結果の Status を見て表示を切り替える
/// </summary>
public class ApiResult
{
    #region 定数

    /// <summary>
    /// APIに接続できないときのメッセージ
    /// </summary>
    public const string NetworkErrorMessage = "API に接続できませんでした。時間をおいて試してください";

    /// <summary>
    /// データが見つからないときのメッセージ
    /// </summary>
    public const string NotFoundMessage = "データが見つかりません。削除された可能性があります";

    #endregion

    #region プロパティ

    /// <summary>
    /// 結果の種類
    /// </summary>
    public ApiStatus Status { get; init; }

    /// <summary>
    /// 項目ごとのエラー文（入力エラーのときだけ。キーは項目名）
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; init; } = new Dictionary<string, string[]>();

    /// <summary>
    /// 成功したかどうか
    /// </summary>
    public bool IsSuccess => Status == ApiStatus.Success;

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 利用者に見せるエラーメッセージを取得
    /// </summary>
    /// <param name="operation">操作名（例：保存）。その他の失敗のときに「保存に失敗しました」の形で使う</param>
    /// <returns>メッセージ（成功時は null）</returns>
    public string? GetErrorMessage(string operation)
    {
        return Status switch
        {
            ApiStatus.Success => null,
            ApiStatus.NetworkError => NetworkErrorMessage,
            ApiStatus.NotFound => NotFoundMessage,

            // 入力エラーは項目ごとのエラー文をまとめて表示（なければ操作名入りの文）
            ApiStatus.ValidationError when Errors.Count > 0 => string.Join(" ", Errors.Values.SelectMany(m => m)),
            _ => $"{operation}に失敗しました",
        };
    }

    #endregion
}

/// <summary>
/// API呼び出しの結果（返すデータがある操作用：取得・登録）
/// </summary>
/// <typeparam name="T">成功時に受け取るデータの型</typeparam>
public class ApiResult<T> : ApiResult
{
    #region プロパティ

    /// <summary>
    /// 受け取ったデータ（成功時だけ値が入る）
    /// </summary>
    public T? Value { get; init; }

    #endregion
}
