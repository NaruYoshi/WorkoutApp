using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Shared.Display;

/// <summary>
/// 区分の表示ルール
/// </summary>
public static class CategoryDisplay
{
    #region プロパティ

    /// <summary>
    /// 全区分（タブの並び順 = enum の順）
    /// </summary>
    public static IReadOnlyList<Category> All { get; } = Enum.GetValues<Category>();

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 区分の表示名を取得（例：フリー）
    /// </summary>
    /// <param name="category">区分</param>
    /// <returns>表示名</returns>
    public static string GetLabel(Category category) => category switch
    {
        Category.Machine => "マシン",
        Category.Free => "フリー",
        Category.Bodyweight => "自重",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "未対応の区分です"),
    };

    #endregion
}
