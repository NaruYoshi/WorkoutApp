using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Shared.Display;

/// <summary>
/// 部位の表示ルール（表示名・マークの文字・色）
/// ※画面ごとに同じ対応表を書かないよう1か所に集約
/// </summary>
public static class BodyPartDisplay
{
    #region プロパティ

    /// <summary>
    /// 全部位（画面での並び順 = enum の順）
    /// </summary>
    public static IReadOnlyList<BodyPart> All { get; } = Enum.GetValues<BodyPart>();

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 部位の表示名を取得（例：背中）
    /// </summary>
    /// <param name="bodyPart">部位</param>
    /// <returns>表示名</returns>
    public static string GetLabel(BodyPart bodyPart) => bodyPart switch
    {
        BodyPart.Chest => "胸",
        BodyPart.Shoulders => "肩",
        BodyPart.Back => "背中",
        BodyPart.Biceps => "二頭",
        BodyPart.Triceps => "三頭",
        BodyPart.Legs => "脚",
        BodyPart.Abs => "腹",
        _ => throw new ArgumentOutOfRangeException(nameof(bodyPart), bodyPart, "未対応の部位です"),
    };

    /// <summary>
    /// マークに入れる1文字を取得（例：背）
    /// </summary>
    /// <param name="bodyPart">部位</param>
    /// <returns>マークの文字</returns>
    public static string GetMark(BodyPart bodyPart) => bodyPart switch
    {
        BodyPart.Chest => "胸",
        BodyPart.Shoulders => "肩",
        BodyPart.Back => "背",
        BodyPart.Biceps => "二",
        BodyPart.Triceps => "三",
        BodyPart.Legs => "脚",
        BodyPart.Abs => "腹",
        _ => throw new ArgumentOutOfRangeException(nameof(bodyPart), bodyPart, "未対応の部位です"),
    };

    /// <summary>
    /// 部位の色を表すCSS変数名を取得（例：--bp-back）
    /// ※実際の色は wwwroot/css/app.css で定義
    /// </summary>
    /// <param name="bodyPart">部位</param>
    /// <returns>CSS変数名</returns>
    public static string GetCssVariable(BodyPart bodyPart) => bodyPart switch
    {
        BodyPart.Chest => "--bp-chest",
        BodyPart.Shoulders => "--bp-shoulders",
        BodyPart.Back => "--bp-back",
        BodyPart.Biceps => "--bp-biceps",
        BodyPart.Triceps => "--bp-triceps",
        BodyPart.Legs => "--bp-legs",
        BodyPart.Abs => "--bp-abs",
        _ => throw new ArgumentOutOfRangeException(nameof(bodyPart), bodyPart, "未対応の部位です"),
    };

    #endregion
}
