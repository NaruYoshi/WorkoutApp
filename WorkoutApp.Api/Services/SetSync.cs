using WorkoutApp.Api.Entities;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Api.Services;

/// <summary>
/// 送られてきたセットを、DBのセットの行に反映する処理
/// ※記録のセットと種目の初期値のセットで同じ動きにするため1か所に集約
/// </summary>
internal static class SetSync
{
    #region 公開メソッド

    /// <summary>
    /// セットを SetNumber で突き合わせて反映
    /// ※既にある SetNumber は更新、ない SetNumber は追加、送られてこなかった SetNumber は削除
    /// </summary>
    /// <typeparam name="TRow">セットの行の型</typeparam>
    /// <param name="rows">今のセットの行（読み込み済みのナビゲーション）</param>
    /// <param name="requested">送られてきたセット（入力チェック済み）</param>
    /// <param name="remove">行を削除する処理（DbSet.Remove など）</param>
    public static void Apply<TRow>(List<TRow> rows, IReadOnlyList<SetRequest> requested, Action<TRow> remove)
        where TRow : class, ISetRow, new()
    {
        var requestedNumbers = requested.Select(s => s.SetNumber).ToHashSet();

        // 送られてこなかったセットを削除（例：3セット → 2セットなら3セット目）
        foreach (TRow removed in rows.Where(r => !requestedNumbers.Contains(r.SetNumber)).ToList())
        {
            rows.Remove(removed);
            remove(removed);
        }

        // 残りの行を番号で引けるようにまとめる
        Dictionary<int, TRow> existing = rows.ToDictionary(r => r.SetNumber);

        foreach (SetRequest set in requested)
        {
            if (!existing.TryGetValue(set.SetNumber, out TRow? row))
            {
                // ないセットは追加（例：2セット → 4セットなら3・4セット目）
                row = new TRow { SetNumber = set.SetNumber };
                rows.Add(row);
            }

            // 値を反映
            row.Reps = set.Reps!.Value;
            row.Weight = set.Weight;
        }
    }

    /// <summary>
    /// セットの行を、元の行と同じ値の新しい行としてコピー
    /// ※前回の記録や種目の初期値から、新しい記録のセットを作るときに使う
    /// </summary>
    /// <typeparam name="TRow">作る行の型</typeparam>
    /// <param name="source">コピー元の行</param>
    /// <returns>SetNumber の順に並んだ新しい行</returns>
    public static List<TRow> Copy<TRow>(IEnumerable<ISetRow> source)
        where TRow : ISetRow, new()
    {
        return source
            .OrderBy(s => s.SetNumber)
            .Select(s => new TRow { SetNumber = s.SetNumber, Reps = s.Reps, Weight = s.Weight })
            .ToList();
    }

    /// <summary>
    /// セットの行を返す形に変換
    /// </summary>
    /// <param name="rows">セットの行</param>
    /// <returns>SetNumber の順に並んだセット</returns>
    public static List<SetResponse> ToResponses(IEnumerable<ISetRow> rows)
    {
        return rows
            .OrderBy(s => s.SetNumber)
            .Select(s => new SetResponse(s.SetNumber, s.Reps, s.Weight))
            .ToList();
    }

    #endregion
}
