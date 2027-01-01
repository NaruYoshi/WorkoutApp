using System.Security.Claims;

namespace WorkoutApp.Api.Identity;

/// <summary>
/// ログイン中のユーザー情報（ClaimsPrincipal）の拡張メソッド
/// </summary>
public static class ClaimsPrincipalExtensions
{
    #region 公開メソッド

    /// <summary>
    /// ログイン中のユーザーIDを取得
    /// ※コントローラーは RequireAuthorization で未ログインを弾くため、ここでは必ずIDがある前提
    /// </summary>
    /// <param name="user">ログイン中のユーザー</param>
    /// <returns>ユーザーID（AspNetUsers.Id）</returns>
    /// <exception cref="InvalidOperationException">ユーザーIDがない場合</exception>
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("ログイン中のユーザーIDがありません");
    }

    #endregion
}
