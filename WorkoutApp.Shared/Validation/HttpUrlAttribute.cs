using System.ComponentModel.DataAnnotations;

namespace WorkoutApp.Shared.Validation;

/// <summary>
/// http または https の絶対URLかどうかを確認する入力チェック
/// ※標準の [Url] は ftp なども通すため、ブラウザで開けるURLだけに限定
/// ※空（null・空文字）は「未入力」として通す（必須かどうかは [Required] の役割）
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class HttpUrlAttribute : ValidationAttribute
{
    #region コンストラクタ

    /// <summary>
    /// 既定のエラーメッセージで作成
    /// </summary>
    public HttpUrlAttribute()
        : base("URLは http:// または https:// で始まる形で入力してください")
    {
    }

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 値が http・https の絶対URLかどうかを判定
    /// </summary>
    /// <param name="value">確認する値</param>
    /// <returns>正しい形式（または未入力）なら true</returns>
    public override bool IsValid(object? value)
    {
        // 未入力はOK
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        // 絶対URLとして読めて、スキームが http か https のときだけOK
        return Uri.TryCreate(text, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    #endregion
}
