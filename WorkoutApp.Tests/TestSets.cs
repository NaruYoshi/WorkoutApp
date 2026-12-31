using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Tests;

/// <summary>
/// テスト用のセットの一覧を作る補助処理
/// </summary>
internal static class TestSets
{
    #region 公開メソッド

    /// <summary>
    /// 同じ回数・重量のセットを指定した数だけ作成（DTO 用）
    /// </summary>
    /// <param name="count">セット数</param>
    /// <param name="reps">回数</param>
    /// <param name="weight">重量（自重なら null）</param>
    /// <returns>SetNumber が 1 からの連番のセット</returns>
    public static List<SetRequest> Create(int count, int? reps, double? weight)
    {
        return Enumerable.Range(1, count)
            .Select(n => new SetRequest { SetNumber = n, Reps = reps, Weight = weight })
            .ToList();
    }

    /// <summary>
    /// 同じ回数・重量のセットを指定した数だけ作成（APIに送る JSON 用）
    /// </summary>
    /// <param name="count">セット数</param>
    /// <param name="reps">回数</param>
    /// <param name="weight">重量（自重なら null）</param>
    /// <returns>JSON にすると [{ "setNumber": 1, "reps": …, "weight": … }, …] になる配列</returns>
    public static object[] Json(int count, int reps, double? weight)
    {
        return Enumerable.Range(1, count)
            .Select(n => (object)new { setNumber = n, reps, weight })
            .ToArray();
    }

    #endregion
}
