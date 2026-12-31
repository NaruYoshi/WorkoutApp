using System.ComponentModel.DataAnnotations;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Shared.Validation;

/// <summary>
/// セットの一覧の入力チェック
/// ※記録のセット（UpdateRecordRequest）と種目の初期値（SaveExerciseRequest）で同じルールを使うため1か所に集約
/// ※入れ子の一覧はフォームの標準機能では確認されないため、親の Validate からここを呼んで1件ずつ確認
/// </summary>
public static class SetListValidation
{
    #region 公開メソッド

    /// <summary>
    /// セットの件数・番号・各セットの値を確認
    /// </summary>
    /// <param name="sets">セットの一覧</param>
    /// <param name="memberName">親の DTO での一覧の項目名（例：Sets）。エラーの項目名に使う</param>
    /// <returns>エラーの一覧（なければ空）</returns>
    public static IEnumerable<ValidationResult> Validate(IReadOnlyList<SetRequest> sets, string memberName)
    {
        // セットの件数（1〜10件）
        if (sets.Count < WorkoutLimits.MinSetCount || sets.Count > WorkoutLimits.MaxSetCount)
        {
            yield return new ValidationResult(
                $"セット数は{WorkoutLimits.MinSetCount}〜{WorkoutLimits.MaxSetCount}にしてください", [memberName]);
            yield break;
        }

        for (int i = 0; i < sets.Count; i++)
        {
            SetRequest set = sets[i];
            int expectedNumber = i + 1;

            // SetNumber が 1 からの連番になっているか
            if (set.SetNumber != expectedNumber)
            {
                yield return new ValidationResult(
                    $"セットの番号は1から順に並べてください（{expectedNumber}セット目の番号が{set.SetNumber}になっています）",
                    [GetMemberName(memberName, i, nameof(SetRequest.SetNumber))]);
            }

            // 途中の空欄（後ろのセットは入力済み）：回数・重量の個別エラーの代わりに、まとめて1件だけ警告
            if (IsGap(sets, i))
            {
                yield return new ValidationResult(
                    $"{expectedNumber}セット目が空欄です。回数と重量を入力してください",
                    [GetMemberName(memberName, i, nameof(SetRequest.Reps))]);
                continue;
            }

            // 回数（必須、1〜1000）
            if (set.Reps is not (>= WorkoutLimits.MinReps and <= WorkoutLimits.MaxReps))
            {
                yield return new ValidationResult(
                    $"{expectedNumber}セット目の回数は{WorkoutLimits.MinReps}〜{WorkoutLimits.MaxReps}で入力してください",
                    [GetMemberName(memberName, i, nameof(SetRequest.Reps))]);
            }

            // 重量（入力したときだけ 0.1〜1000。空欄が許されるかは区分しだいのため ValidateWeightRequired で確認）
            if (set.Weight is { } weight && weight is < WorkoutLimits.MinWeight or > WorkoutLimits.MaxWeight)
            {
                yield return new ValidationResult(
                    $"{expectedNumber}セット目の重量は{WorkoutLimits.MinWeight}〜{WorkoutLimits.MaxWeight}で入力してください",
                    [GetMemberName(memberName, i, nameof(SetRequest.Weight))]);
            }
        }
    }

    /// <summary>
    /// 区分から見て、重量が空のセットがあるかどうかを判定
    /// </summary>
    /// <param name="sets">セットの一覧</param>
    /// <param name="category">種目の区分</param>
    /// <returns>自重以外の区分で重量が空のセットがあれば true</returns>
    public static bool HasMissingWeight(IEnumerable<SetRequest> sets, Category category)
    {
        return category != Category.Bodyweight && sets.Any(s => s.Weight is null);
    }

    /// <summary>
    /// 自重以外の区分で、重量が空のセットを1件ずつエラーにする
    /// </summary>
    /// <param name="sets">セットの一覧</param>
    /// <param name="category">種目の区分</param>
    /// <param name="memberName">親の DTO での一覧の項目名（例：Sets）</param>
    /// <returns>エラーの一覧（なければ空）</returns>
    public static IEnumerable<ValidationResult> ValidateWeightRequired(IReadOnlyList<SetRequest> sets, Category category, string memberName)
    {
        // 自重の種目は重量の空欄を許す
        if (category == Category.Bodyweight)
        {
            yield break;
        }

        for (int i = 0; i < sets.Count; i++)
        {
            // 途中の空欄は Validate で「空欄です」と警告済みなので、ここでは重ねて出さない
            if (sets[i].Weight is null && !IsGap(sets, i))
            {
                yield return new ValidationResult(
                    $"{i + 1}セット目の重量を入力してください（自重の種目だけ空欄にできます）",
                    [GetMemberName(memberName, i, nameof(SetRequest.Weight))]);
            }
        }
    }

    /// <summary>
    /// セットの項目のエラー用の名前を作成（例：Sets[0].Reps）
    /// ※画面はこの名前で、どの欄を赤枠にするかを判定
    /// </summary>
    /// <param name="memberName">親の DTO での一覧の項目名</param>
    /// <param name="index">セットの行番号（0 始まり）</param>
    /// <param name="field">セットの項目名</param>
    /// <returns>エラー用の名前</returns>
    public static string GetMemberName(string memberName, int index, string field)
    {
        return $"{memberName}[{index}].{field}";
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 途中の空欄のセットかどうかを判定（回数・重量が両方空で、後ろに入力済みのセットがある）
    /// ※例：1・3セット目だけ入力したときの2セット目
    /// </summary>
    /// <param name="sets">セットの一覧</param>
    /// <param name="index">判定するセットの行番号（0 始まり）</param>
    /// <returns>途中の空欄なら true</returns>
    private static bool IsGap(IReadOnlyList<SetRequest> sets, int index)
    {
        return SetListEditor.IsEmpty(sets[index])
            && sets.Skip(index + 1).Any(s => !SetListEditor.IsEmpty(s));
    }

    #endregion
}
