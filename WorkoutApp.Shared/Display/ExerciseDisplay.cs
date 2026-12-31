using System.Globalization;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Shared.Display;

/// <summary>
/// 種目の表示ルール（種目選択の一覧に出す説明文など）
/// </summary>
public static class ExerciseDisplay
{
    #region 公開メソッド

    /// <summary>
    /// 種目の初期値をまとめた説明文を作成
    /// ※セットごとに値が違うときは範囲で表示（例：胸 · 3セット · 60〜70kg × 8〜10回）
    /// </summary>
    /// <param name="exercise">種目</param>
    /// <returns>説明文</returns>
    public static string GetSummary(ExerciseResponse exercise)
    {
        string bodyPart = BodyPartDisplay.GetLabel(exercise.BodyPart);
        IReadOnlyList<SetResponse> sets = exercise.DefaultSets;
        if (sets.Count == 0)
        {
            return bodyPart;
        }

        // 回数の範囲（例：10回、8〜10回）
        string reps = FormatRange(sets.Min(s => s.Reps), sets.Max(s => s.Reps), r => r.ToString(CultureInfo.InvariantCulture));
        string load = $"{reps}回";

        // 重量が入っているセットがあれば、重量の範囲も付ける（自重で全セット空なら回数だけ）
        List<double> weights = sets.Where(s => s.Weight is not null).Select(s => s.Weight!.Value).ToList();
        if (weights.Count > 0)
        {
            load = $"{FormatRange(weights.Min(), weights.Max(), FormatWeight)}kg × {load}";
        }

        return $"{bodyPart} · {sets.Count}セット · {load}";
    }

    /// <summary>
    /// 重量を表示用の文字にする（不要な 0 は付けない。例：60、62.5）
    /// </summary>
    /// <param name="weight">重量（kg）</param>
    /// <returns>表示用の文字</returns>
    public static string FormatWeight(double weight)
    {
        // 端末の言語設定に左右されないよう、小数点は常に「.」
        return weight.ToString("0.##", CultureInfo.InvariantCulture);
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 最小と最大を範囲の文字にする（同じなら1つだけ。例：10、8〜10）
    /// </summary>
    /// <typeparam name="T">値の型</typeparam>
    /// <param name="min">最小</param>
    /// <param name="max">最大</param>
    /// <param name="format">値を文字にする処理</param>
    /// <returns>範囲の文字</returns>
    private static string FormatRange<T>(T min, T max, Func<T, string> format)
    {
        return EqualityComparer<T>.Default.Equals(min, max)
            ? format(min)
            : $"{format(min)}〜{format(max)}";
    }

    #endregion
}
