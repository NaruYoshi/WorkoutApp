using Microsoft.AspNetCore.Identity;
using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Api.Identity;

/// <summary>
/// パスワードに英字が含まれるか確認するチェック
/// ※Identity 標準のオプションには「英字（大文字・小文字どちらでも可）」がないため自作
/// </summary>
public class LetterPasswordValidator : IPasswordValidator<IdentityUser>
{
    #region 公開メソッド

    /// <summary>
    /// パスワードを確認
    /// </summary>
    /// <param name="manager">ユーザー管理（未使用）</param>
    /// <param name="user">登録するユーザー（未使用）</param>
    /// <param name="password">パスワード</param>
    /// <returns>確認結果</returns>
    public Task<IdentityResult> ValidateAsync(UserManager<IdentityUser> manager, IdentityUser user, string? password)
    {
        // 英字を含めば成功
        if (AccountRules.HasLetter(password ?? ""))
        {
            return Task.FromResult(IdentityResult.Success);
        }

        return Task.FromResult(IdentityResult.Failed(new IdentityError
        {
            Code = "PasswordRequiresLetter",
            Description = AccountRules.PasswordRequiresLetterMessage,
        }));
    }

    #endregion
}
