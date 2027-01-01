using Microsoft.EntityFrameworkCore;

namespace WorkoutApp.Api.Data;

/// <summary>
/// 持ち主のいない種目（ログイン機能を入れる前のデータ）を、ユーザーに引き継ぐクラス
/// ※ユーザーが1人だけのときに限り、その人の種目にする（2人以上なら誰のものか決められないため何もしない）
/// ※記録・セットは種目をたどってユーザーが決まるため、種目だけ引き継げばよい
/// </summary>
/// <param name="db">DBアクセス</param>
/// <param name="logger">ログ出力</param>
public class OrphanDataClaimer(WorkoutDbContext db, ILogger<OrphanDataClaimer> logger)
{
    #region 公開メソッド

    /// <summary>
    /// 持ち主のいない種目をユーザーに引き継ぐ
    /// </summary>
    /// <returns>引き継いだ種目の件数</returns>
    public async Task<int> ClaimAsync()
    {
        // 持ち主のいない種目がなければ何もしない（普段はここで終わり）
        if (!await db.Exercises.AnyAsync(e => e.UserId == null))
        {
            return 0;
        }

        // ユーザーを2件まで取得（1人かどうかが分かればよい）
        List<string> userIds = await db.Users.Select(u => u.Id).Take(2).ToListAsync();

        if (userIds.Count == 0)
        {
            logger.LogInformation("持ち主のいない種目があります。最初のユーザーが登録された後、APIを再起動すると引き継ぎます");
            return 0;
        }

        if (userIds.Count > 1)
        {
            logger.LogWarning("ユーザーが2人以上いるため、持ち主のいない種目は引き継ぎません");
            return 0;
        }

        // ユーザーが1人だけなので、その人の種目にする
        string userId = userIds[0];
        int count = await db.Exercises
            .Where(e => e.UserId == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(e => e.UserId, userId));

        logger.LogInformation("持ち主のいない種目 {Count} 件をユーザーに引き継ぎました", count);
        return count;
    }

    /// <summary>
    /// アプリ起動時に引き継ぎを実行
    /// ※失敗してもアプリは起動させる（ログだけ出力）
    /// </summary>
    /// <param name="services">アプリのサービス</param>
    public static async Task RunAtStartupAsync(IServiceProvider services)
    {
        using IServiceScope scope = services.CreateScope();
        OrphanDataClaimer claimer = scope.ServiceProvider.GetRequiredService<OrphanDataClaimer>();

        try
        {
            await claimer.ClaimAsync();
        }
        catch (Exception ex)
        {
            claimer.LogFailure(ex);
        }
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 引き継ぎの失敗をログに出力
    /// </summary>
    /// <param name="ex">発生した例外</param>
    private void LogFailure(Exception ex)
    {
        logger.LogError(ex, "持ち主のいない種目の引き継ぎに失敗しました");
    }

    #endregion
}
