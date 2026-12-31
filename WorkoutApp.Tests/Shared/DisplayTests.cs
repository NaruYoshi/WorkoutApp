using WorkoutApp.Shared.Display;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Shared;

/// <summary>
/// 部位・区分・種目の表示ルールのテスト
/// </summary>
public class DisplayTests
{
    #region 部位・区分

    /// <summary>
    /// すべての部位に、表示名・マークの文字・CSS変数名があること
    /// </summary>
    [Fact]
    public void BodyPartDisplay_AllPartsHaveLabelMarkAndColor()
    {
        foreach (BodyPart part in BodyPartDisplay.All)
        {
            Assert.False(string.IsNullOrEmpty(BodyPartDisplay.GetLabel(part)));
            Assert.Equal(1, BodyPartDisplay.GetMark(part).Length);
            Assert.StartsWith("--bp-", BodyPartDisplay.GetCssVariable(part));
        }
    }

    /// <summary>
    /// 部位のマークの文字が設計書どおりであること
    /// </summary>
    [Fact]
    public void BodyPartDisplay_MarksMatchDesign()
    {
        // Act（実行）
        string marks = string.Concat(BodyPartDisplay.All.Select(BodyPartDisplay.GetMark));

        // Assert（検証）
        Assert.Equal("胸肩背二三脚腹", marks);
    }

    /// <summary>
    /// 区分の表示名が設計書どおりであること
    /// </summary>
    [Fact]
    public void CategoryDisplay_LabelsMatchDesign()
    {
        Assert.Equal(["マシン", "フリー", "自重"], CategoryDisplay.All.Select(CategoryDisplay.GetLabel));
    }

    #endregion

    #region 種目

    /// <summary>
    /// 種目の説明文が「部位 · セット数 · 重量 × 回数」になること
    /// </summary>
    [Fact]
    public void ExerciseDisplay_GetSummary_WithWeight()
    {
        // Arrange（準備）
        var exercise = CreateExercise(Category.Free, BodyPart.Chest, new SetResponse(1, 10, 62.5), new SetResponse(2, 10, 62.5), new SetResponse(3, 10, 62.5));

        // Act（実行）
        string summary = ExerciseDisplay.GetSummary(exercise);

        // Assert（検証）
        Assert.Equal("胸 · 3セット · 62.5kg × 10回", summary);
    }

    /// <summary>
    /// セットごとに値が違う種目は、重量・回数を範囲で表示すること
    /// </summary>
    [Fact]
    public void ExerciseDisplay_GetSummary_DifferentSets_ShowsRange()
    {
        // Arrange（準備）
        var exercise = CreateExercise(Category.Free, BodyPart.Chest, new SetResponse(1, 10, 60), new SetResponse(2, 8, 70));

        // Act（実行）
        string summary = ExerciseDisplay.GetSummary(exercise);

        // Assert（検証）
        Assert.Equal("胸 · 2セット · 60〜70kg × 8〜10回", summary);
    }

    /// <summary>
    /// 重量が空（自重）の種目は、回数だけ表示すること
    /// </summary>
    [Fact]
    public void ExerciseDisplay_GetSummary_WithoutWeight()
    {
        // Arrange（準備）
        var exercise = CreateExercise(Category.Bodyweight, BodyPart.Back, new SetResponse(1, 8, null), new SetResponse(2, 8, null), new SetResponse(3, 8, null));

        // Act（実行）
        string summary = ExerciseDisplay.GetSummary(exercise);

        // Assert（検証）
        Assert.Equal("背中 · 3セット · 8回", summary);
    }

    #endregion

    #region セット数の増減

    /// <summary>
    /// セット数を増やすと、最後のセットの回数・重量をコピーした行が後ろに足されること
    /// </summary>
    [Fact]
    public void SetListEditor_Resize_Increase_CopiesLastSet()
    {
        // Arrange（準備）
        List<SetRequest> sets = TestSets.Create(2, 10, 60);
        sets[1].Reps = 8;

        // Act（実行）
        SetListEditor.Resize(sets, 4);

        // Assert（検証）
        Assert.Equal([1, 2, 3, 4], sets.Select(s => s.SetNumber));
        Assert.Equal([10, 8, 8, 8], sets.Select(s => s.Reps));
    }

    /// <summary>
    /// セット数を減らすと、後ろの行から消えること
    /// </summary>
    [Fact]
    public void SetListEditor_Resize_Decrease_RemovesFromEnd()
    {
        // Arrange（準備）
        List<SetRequest> sets = TestSets.Create(3, 10, 60);
        sets[0].Reps = 12;

        // Act（実行）
        SetListEditor.Resize(sets, 1);

        // Assert（検証）
        SetRequest only = Assert.Single(sets);
        Assert.Equal(12, only.Reps);
    }

    #endregion

    #region 空欄のセットの埋め方

    /// <summary>
    /// 5セットで3セット目まで入れると、4・5セット目に3セット目の回数・重量が入ること
    /// </summary>
    [Fact]
    public void SetListEditor_FillTrailingEmptySets_CopiesLastFilledSet()
    {
        // Arrange（準備）（1〜3セット目は別々の値、4・5セット目は空欄）
        List<SetRequest> sets = TestSets.Create(5, 10, 60);
        sets[1].Reps = 8;
        sets[2].Reps = 6;
        sets[2].Weight = 70;
        ClearSets(sets, 3, 4);

        // Act（実行）
        SetListEditor.FillTrailingEmptySets(sets);

        // Assert（検証）
        Assert.Equal([10, 8, 6, 6, 6], sets.Select(s => s.Reps));
        Assert.Equal([60, 60, 70, 70, 70], sets.Select(s => s.Weight));
    }

    /// <summary>
    /// 1セット目だけ入れると、残りのセットがすべて同じ回数・重量になること
    /// </summary>
    [Fact]
    public void SetListEditor_FillTrailingEmptySets_OnlyFirstSet_CopiesToAll()
    {
        // Arrange（準備）
        List<SetRequest> sets = TestSets.Create(4, 12, 40);
        ClearSets(sets, 1, 2, 3);

        // Act（実行）
        SetListEditor.FillTrailingEmptySets(sets);

        // Assert（検証）
        Assert.All(sets, s => Assert.Equal((12, 40.0), (s.Reps, s.Weight)));
    }

    /// <summary>
    /// 途中の空欄（1・3セット目だけ入力したときの2セット目）は埋めないこと
    /// </summary>
    [Fact]
    public void SetListEditor_FillTrailingEmptySets_GapIsNotFilled()
    {
        // Arrange（準備）
        List<SetRequest> sets = TestSets.Create(3, 10, 60);
        ClearSets(sets, 1);

        // Act（実行）
        SetListEditor.FillTrailingEmptySets(sets);

        // Assert（検証）
        Assert.True(SetListEditor.IsEmpty(sets[1]));
    }

    /// <summary>
    /// すべて空欄なら何も入らないこと（入力チェックで1セット目のエラーになる）
    /// </summary>
    [Fact]
    public void SetListEditor_FillTrailingEmptySets_AllEmpty_StaysEmpty()
    {
        // Arrange（準備）
        List<SetRequest> sets = TestSets.Create(3, 10, 60);
        ClearSets(sets, 0, 1, 2);

        // Act（実行）
        SetListEditor.FillTrailingEmptySets(sets);

        // Assert（検証）
        Assert.All(sets, s => Assert.True(SetListEditor.IsEmpty(s)));
    }

    #endregion

    #region 共通メソッド

    /// <summary>
    /// テスト用の種目を作成
    /// </summary>
    /// <param name="category">区分</param>
    /// <param name="bodyPart">部位</param>
    /// <param name="sets">初期値のセット</param>
    /// <returns>種目</returns>
    private static ExerciseResponse CreateExercise(Category category, BodyPart bodyPart, params SetResponse[] sets)
    {
        return new ExerciseResponse(1, "種目", category, bodyPart, null, null, sets);
    }

    /// <summary>
    /// 指定した行のセットの回数・重量を空欄にする
    /// </summary>
    /// <param name="sets">セットの一覧</param>
    /// <param name="indexes">空欄にする行番号（0 始まり）</param>
    private static void ClearSets(List<SetRequest> sets, params int[] indexes)
    {
        foreach (int index in indexes)
        {
            sets[index].Reps = null;
            sets[index].Weight = null;
        }
    }

    #endregion
}
