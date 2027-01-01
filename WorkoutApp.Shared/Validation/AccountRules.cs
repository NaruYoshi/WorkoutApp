namespace WorkoutApp.Shared.Validation;

/// <summary>
/// アカウント（メールアドレスとパスワード）のルール
/// ※画面の入力チェックと API（Identity の設定）で同じルールを使うため1か所に集約
/// </summary>
public static class AccountRules
{
    #region 定数

    /// <summary>
    /// パスワードの最小文字数
    /// </summary>
    public const int PasswordMinLength = 8;

    /// <summary>
    /// パスワードの最大文字数（極端に長い入力を防ぐための上限）
    /// </summary>
    public const int PasswordMaxLength = 100;

    /// <summary>
    /// メールアドレスの最大文字数（Identity のメールアドレス列の長さ）
    /// </summary>
    public const int EmailMaxLength = 256;

    #endregion

    #region メッセージ

    /// <summary>
    /// パスワードが短いときのメッセージ
    /// </summary>
    public static readonly string PasswordTooShortMessage = $"パスワードは{PasswordMinLength}文字以上にしてください";

    /// <summary>
    /// パスワードに英字がないときのメッセージ
    /// </summary>
    public const string PasswordRequiresLetterMessage = "パスワードに英字を含めてください";

    /// <summary>
    /// パスワードに数字がないときのメッセージ
    /// </summary>
    public const string PasswordRequiresDigitMessage = "パスワードに数字を含めてください";

    /// <summary>
    /// 登録済みのメールアドレスのときのメッセージ
    /// </summary>
    public const string DuplicateEmailMessage = "このメールアドレスは登録済みです";

    /// <summary>
    /// メールアドレスの形式が違うときのメッセージ
    /// </summary>
    public const string InvalidEmailMessage = "メールアドレスの形式が正しくありません";

    /// <summary>
    /// ログインに失敗したときのメッセージ
    /// ※メールアドレスとパスワードのどちらが違うかは教えない
    /// </summary>
    public const string LoginFailedMessage = "メールアドレスかパスワードが違います";

    #endregion

    #region 公開メソッド

    /// <summary>
    /// パスワードがルールに合っているか確認
    /// </summary>
    /// <param name="password">パスワード</param>
    /// <returns>ルールに合わない点のメッセージ（合っていれば空）</returns>
    public static IEnumerable<string> CheckPassword(string? password)
    {
        password ??= "";

        // 文字数
        if (password.Length < PasswordMinLength)
        {
            yield return PasswordTooShortMessage;
        }

        // 英字（半角の a〜z、A〜Z）
        if (!HasLetter(password))
        {
            yield return PasswordRequiresLetterMessage;
        }

        // 数字（半角の 0〜9）
        if (!password.Any(char.IsAsciiDigit))
        {
            yield return PasswordRequiresDigitMessage;
        }
    }

    /// <summary>
    /// 半角英字を1文字以上含むか確認
    /// </summary>
    /// <param name="password">パスワード</param>
    /// <returns>含めば true</returns>
    public static bool HasLetter(string password)
    {
        return password.Any(char.IsAsciiLetter);
    }

    #endregion
}
