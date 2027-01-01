using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Tests.Shared;

/// <summary>
/// ReturnUrlRules（ログイン後に戻る画面のURLのルール）のテスト
/// </summary>
public class ReturnUrlRulesTests
{
    #region アプリ内のURL

    /// <summary>
    /// アプリ内の画面のURLは、そのまま（先頭の / は外して）戻り先になること
    /// </summary>
    /// <param name="returnUrl">クエリの returnUrl</param>
    /// <param name="expected">戻り先</param>
    [Theory]
    [InlineData("records/3", "records/3")]
    [InlineData("/records/3", "records/3")]
    [InlineData("?date=2026-12-28", "?date=2026-12-28")]
    [InlineData("records/new?date=2026-12-28&category=Free", "records/new?date=2026-12-28&category=Free")]
    [InlineData("settings/help", "settings/help")]
    public void Sanitize_AppUrl_ReturnsRelativeUrl(string returnUrl, string expected)
    {
        // Act（実行）
        string result = ReturnUrlRules.Sanitize(returnUrl);

        // Assert（検証）
        Assert.Equal(expected, result);
    }

    #endregion

    #region 使えないURL

    /// <summary>
    /// 外部サイトへ飛ばせる形・ログイン画面・空・長すぎる値は、カレンダー画面（""）になること
    /// </summary>
    /// <param name="returnUrl">クエリの returnUrl</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://evil.example")]
    [InlineData("//evil.example")]
    [InlineData("///evil.example")]
    [InlineData("\t//evil.example")]
    [InlineData(" //evil.example")]
    [InlineData("\n//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("\\\\evil.example")]
    [InlineData("%2F%2Fevil.example")]
    [InlineData("javascript:alert(1)")]
    [InlineData("login")]
    [InlineData("login?returnUrl=records/3")]
    [InlineData("/Register")]
    public void Sanitize_UnsafeUrl_ReturnsDefault(string? returnUrl)
    {
        // Act（実行）
        string result = ReturnUrlRules.Sanitize(returnUrl);

        // Assert（検証）
        Assert.Equal(ReturnUrlRules.DefaultUrl, result);
    }

    /// <summary>
    /// 最大文字数を超える値は、カレンダー画面（""）になること
    /// </summary>
    [Fact]
    public void Sanitize_TooLong_ReturnsDefault()
    {
        // Arrange（準備）
        string returnUrl = new('a', ReturnUrlRules.MaxLength + 1);

        // Act（実行）
        string result = ReturnUrlRules.Sanitize(returnUrl);

        // Assert（検証）
        Assert.Equal(ReturnUrlRules.DefaultUrl, result);
    }

    #endregion
}
