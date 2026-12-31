namespace WorkoutApp.Shared.Dtos;

/// <summary>
/// 画面でセット数を変えたときの、セットの一覧の増減ルール
/// ※種目登録・記録詳細の両方の画面で同じ動きにするため1か所に集約
/// </summary>
public static class SetListEditor
{
    #region 公開メソッド

    /// <summary>
    /// セットの一覧を指定したセット数にする
    /// ※増やすときは最後のセットの回数・重量をコピーした行を後ろに足し、減らすときは後ろの行から消す
    /// </summary>
    /// <param name="sets">セットの一覧（直接書き換える）</param>
    /// <param name="count">新しいセット数</param>
    public static void Resize(List<SetRequest> sets, int count)
    {
        // 足りない分を、最後のセットのコピーで追加
        while (sets.Count < count)
        {
            SetRequest? last = sets.LastOrDefault();
            sets.Add(new SetRequest
            {
                SetNumber = sets.Count + 1,
                Reps = last?.Reps,
                Weight = last?.Weight,
            });
        }

        // 多い分を、後ろから削除
        while (sets.Count > count && sets.Count > 0)
        {
            sets.RemoveAt(sets.Count - 1);
        }
    }

    /// <summary>
    /// 最後に入力したセットより後ろの空欄のセットに、そのセットの回数・重量をコピー
    /// ※例：5セットで3セット目まで入れたら、4・5セット目に3セット目の内容が入る
    /// ※途中の空欄（例：1・3セット目だけ入力）は埋めない。入力チェックで警告する
    /// </summary>
    /// <param name="sets">セットの一覧（直接書き換える）</param>
    public static void FillTrailingEmptySets(List<SetRequest> sets)
    {
        // 最後に入力したセットを探す（1件もなければ何もしない）
        int lastFilledIndex = sets.FindLastIndex(s => !IsEmpty(s));
        if (lastFilledIndex < 0)
        {
            return;
        }

        // それより後ろは、すべて空欄なのでコピーで埋める
        SetRequest source = sets[lastFilledIndex];
        for (int i = lastFilledIndex + 1; i < sets.Count; i++)
        {
            sets[i].Reps = source.Reps;
            sets[i].Weight = source.Weight;
        }
    }

    /// <summary>
    /// 回数も重量も入力していないセットかどうかを判定
    /// </summary>
    /// <param name="set">セット</param>
    /// <returns>回数・重量の両方が空なら true</returns>
    public static bool IsEmpty(SetRequest set)
    {
        return set.Reps is null && set.Weight is null;
    }

    /// <summary>
    /// 返ってきたセットを、編集用のセットの一覧にコピー
    /// </summary>
    /// <param name="sets">APIが返したセット</param>
    /// <returns>編集用のセットの一覧</returns>
    public static List<SetRequest> ToRequests(IEnumerable<SetResponse> sets)
    {
        return sets
            .Select(s => new SetRequest { SetNumber = s.SetNumber, Reps = s.Reps, Weight = s.Weight })
            .ToList();
    }

    #endregion
}
