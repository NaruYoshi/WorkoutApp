using System.Text.Json.Serialization;

namespace WorkoutApp.Shared.Enums;

/// <summary>
/// 種目の区分
/// ※JSONでは数字ではなく名前（"Machine" など）で送受信
/// ※並び順は画面のタブの並び順
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<Category>))]
public enum Category
{
    /// <summary>
    /// マシン
    /// </summary>
    Machine,

    /// <summary>
    /// フリーウェイト
    /// </summary>
    Free,

    /// <summary>
    /// 自重（重量の入力が不要）
    /// </summary>
    Bodyweight,
}
