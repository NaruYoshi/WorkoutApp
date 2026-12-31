using System.Text.Json.Serialization;

namespace WorkoutApp.Shared.Enums;

/// <summary>
/// 鍛える部位
/// ※JSONでは数字ではなく名前（"Chest" など）で送受信
/// ※並び順は画面（ホイールピッカー・カレンダーのマーク）の並び順
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<BodyPart>))]
public enum BodyPart
{
    /// <summary>
    /// 胸
    /// </summary>
    Chest,

    /// <summary>
    /// 肩
    /// </summary>
    Shoulders,

    /// <summary>
    /// 背中
    /// </summary>
    Back,

    /// <summary>
    /// 二頭（腕の前側）
    /// </summary>
    Biceps,

    /// <summary>
    /// 三頭（腕の後ろ側）
    /// </summary>
    Triceps,

    /// <summary>
    /// 脚
    /// </summary>
    Legs,

    /// <summary>
    /// 腹
    /// </summary>
    Abs,
}
