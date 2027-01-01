using Microsoft.AspNetCore.Identity;
using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Api.Identity;

/// <summary>
/// Identity のエラーメッセージを日本語にするクラス
/// ※新規登録で起こりうるエラーだけ日本語化（それ以外は英語のまま）
/// ※ユーザー名にはメールアドレスを使うため、ユーザー名のエラーもメールアドレスの文言にする
/// </summary>
public class JapaneseIdentityErrorDescriber : IdentityErrorDescriber
{
    #region メールアドレス

    /// <summary>
    /// メールアドレスが登録済み
    /// </summary>
    /// <param name="email">メールアドレス</param>
    /// <returns>エラー</returns>
    public override IdentityError DuplicateEmail(string email)
        => new() { Code = nameof(DuplicateEmail), Description = AccountRules.DuplicateEmailMessage };

    /// <summary>
    /// ユーザー名（＝メールアドレス）が登録済み
    /// </summary>
    /// <param name="userName">ユーザー名</param>
    /// <returns>エラー</returns>
    public override IdentityError DuplicateUserName(string userName)
        => new() { Code = nameof(DuplicateUserName), Description = AccountRules.DuplicateEmailMessage };

    /// <summary>
    /// メールアドレスの形式が違う
    /// </summary>
    /// <param name="email">メールアドレス</param>
    /// <returns>エラー</returns>
    public override IdentityError InvalidEmail(string? email)
        => new() { Code = nameof(InvalidEmail), Description = AccountRules.InvalidEmailMessage };

    /// <summary>
    /// ユーザー名（＝メールアドレス）に使えない文字がある
    /// </summary>
    /// <param name="userName">ユーザー名</param>
    /// <returns>エラー</returns>
    public override IdentityError InvalidUserName(string? userName)
        => new() { Code = nameof(InvalidUserName), Description = AccountRules.InvalidEmailMessage };

    #endregion

    #region パスワード

    /// <summary>
    /// パスワードが短い
    /// </summary>
    /// <param name="length">最小文字数</param>
    /// <returns>エラー</returns>
    public override IdentityError PasswordTooShort(int length)
        => new() { Code = nameof(PasswordTooShort), Description = AccountRules.PasswordTooShortMessage };

    /// <summary>
    /// パスワードに数字がない
    /// </summary>
    /// <returns>エラー</returns>
    public override IdentityError PasswordRequiresDigit()
        => new() { Code = nameof(PasswordRequiresDigit), Description = AccountRules.PasswordRequiresDigitMessage };

    #endregion
}
