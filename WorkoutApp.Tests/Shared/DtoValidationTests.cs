using System.ComponentModel.DataAnnotations;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Shared;

/// <summary>
/// Shared の DTO の入力チェックのテスト（N-03）
/// ※画面のフォームと同じ Validator.TryValidateObject で確認し、APIと同じルールが動くことを確かめる
/// </summary>
public class DtoValidationTests
{
    #region 種目

    /// <summary>
    /// 正しい内容の種目はエラーにならないこと
    /// </summary>
    [Fact]
    public void SaveExerciseRequest_Valid_HasNoErrors()
    {
        // Act（実行）
        List<ValidationResult> errors = Validate(CreateExercise());

        // Assert（検証）
        Assert.Empty(errors);
    }

    /// <summary>
    /// 名前が空・51文字、セット数11、1セット目の回数0、2セット目の重量0、URLが http 以外は、該当する項目のエラーになること
    /// </summary>
    /// <param name="field">エラーになるはずの項目名</param>
    [Theory]
    [InlineData(nameof(SaveExerciseRequest.Name))]
    [InlineData("DefaultSets")]
    [InlineData("DefaultSets[0].Reps")]
    [InlineData("DefaultSets[1].Weight")]
    [InlineData(nameof(SaveExerciseRequest.Url))]
    public void SaveExerciseRequest_InvalidField_HasErrorOnThatField(string field)
    {
        // Arrange（準備）（1項目だけ不正な値にする）
        SaveExerciseRequest request = CreateExercise();
        switch (field)
        {
            case nameof(SaveExerciseRequest.Name): request.Name = new string('あ', 51); break;
            case "DefaultSets": request.DefaultSets = TestSets.Create(11, 10, 60); break;
            case "DefaultSets[0].Reps": request.DefaultSets[0].Reps = 0; break;
            case "DefaultSets[1].Weight": request.DefaultSets[1].Weight = 0; break;
            case nameof(SaveExerciseRequest.Url): request.Url = "javascript:alert(1)"; break;
        }

        // Act（実行）
        List<ValidationResult> errors = Validate(request);

        // Assert（検証）
        ValidationResult error = Assert.Single(errors);
        Assert.Contains(field, error.MemberNames);
    }

    /// <summary>
    /// 自重なら重量が空でもよく、フリー・マシンなら重量が空のセットがエラーになること
    /// </summary>
    /// <param name="category">区分</param>
    /// <param name="expectError">エラーになるはずか</param>
    [Theory]
    [InlineData(Category.Bodyweight, false)]
    [InlineData(Category.Free, true)]
    [InlineData(Category.Machine, true)]
    public void SaveExerciseRequest_WeightRequiredUnlessBodyweight(Category category, bool expectError)
    {
        // Arrange（準備）
        SaveExerciseRequest request = CreateExercise();
        request.Category = category;
        request.DefaultSets[1].Weight = null;

        // Act（実行）
        List<ValidationResult> errors = Validate(request);

        // Assert（検証）
        Assert.Equal(expectError, errors.Any(e => e.MemberNames.Contains("DefaultSets[1].Weight")));
    }

    /// <summary>
    /// 区分・部位が未選択だとエラーになること
    /// </summary>
    [Fact]
    public void SaveExerciseRequest_MissingCategoryAndBodyPart_HasErrors()
    {
        // Arrange（準備）
        SaveExerciseRequest request = CreateExercise();
        request.Category = null;
        request.BodyPart = null;

        // Act（実行）
        List<ValidationResult> errors = Validate(request);

        // Assert（検証）
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(SaveExerciseRequest.Category)));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(SaveExerciseRequest.BodyPart)));
    }

    /// <summary>
    /// 1・3セット目だけ入れたとき、2セット目に「空欄です」の警告が1件だけ出ること
    /// ※回数・重量の個別エラーは重ねて出さない
    /// </summary>
    [Fact]
    public void SaveExerciseRequest_GapSet_HasSingleEmptyWarning()
    {
        // Arrange（準備）（区分はフリーなので、ふつうは重量の空欄もエラーになる）
        SaveExerciseRequest request = CreateExercise();
        request.DefaultSets = TestSets.Create(3, 10, 60);
        request.DefaultSets[1].Reps = null;
        request.DefaultSets[1].Weight = null;

        // Act（実行）
        List<ValidationResult> errors = Validate(request);

        // Assert（検証）
        ValidationResult error = Assert.Single(errors);
        Assert.Contains("DefaultSets[1].Reps", error.MemberNames);
        Assert.Contains("2セット目が空欄です", error.ErrorMessage);
    }

    #endregion

    #region 記録

    /// <summary>
    /// 正しいセットはエラーにならないこと
    /// </summary>
    [Fact]
    public void UpdateRecordRequest_Valid_HasNoErrors()
    {
        // Act（実行）
        List<ValidationResult> errors = Validate(CreateRecord(1, 2, 3));

        // Assert（検証）
        Assert.Empty(errors);
    }

    /// <summary>
    /// セットが0件・11件、SetNumber が飛んでいる場合はエラーになること
    /// </summary>
    /// <param name="setNumbers">セットの SetNumber</param>
    [Theory]
    [InlineData(new int[0])]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 })]
    [InlineData(new[] { 1, 3 })]
    [InlineData(new[] { 2, 1 })]
    public void UpdateRecordRequest_InvalidSetNumbers_HasErrors(int[] setNumbers)
    {
        // Act（実行）
        List<ValidationResult> errors = Validate(CreateRecord(setNumbers));

        // Assert（検証）
        Assert.NotEmpty(errors);
    }

    /// <summary>
    /// 回数・重量が範囲外のセットは、何セット目かがわかるエラーになること
    /// </summary>
    [Fact]
    public void UpdateRecordRequest_OutOfRangeValues_NamesTheSet()
    {
        // Arrange（準備）
        UpdateRecordRequest request = CreateRecord(1, 2);
        request.Sets[1].Reps = 0;
        request.Sets[1].Weight = 1001;

        // Act（実行）
        List<ValidationResult> errors = Validate(request);

        // Assert（検証）
        Assert.Equal(2, errors.Count);
        Assert.All(errors, e => Assert.StartsWith("2セット目", e.ErrorMessage));
    }

    /// <summary>
    /// 重量の空欄は、自重の種目だけ許されること
    /// </summary>
    [Fact]
    public void UpdateRecordRequest_HasMissingWeight_DependsOnCategory()
    {
        // Arrange（準備）
        UpdateRecordRequest request = CreateRecord(1);
        request.Sets[0].Weight = null;

        // Act・Assert（実行・検証）
        Assert.Empty(Validate(request));
        Assert.False(request.HasMissingWeight(Category.Bodyweight));
        Assert.True(request.HasMissingWeight(Category.Free));
    }

    #endregion

    #region アカウント

    /// <summary>
    /// ルールに合うパスワードと一致する確認用パスワードならエラーにならないこと
    /// </summary>
    [Fact]
    public void RegisterForm_Valid_HasNoErrors()
    {
        // Act（実行）
        List<ValidationResult> errors = Validate(new RegisterForm
        {
            Email = "user@example.com",
            Password = "password1",
            ConfirmPassword = "password1",
        });

        // Assert（検証）
        Assert.Empty(errors);
    }

    /// <summary>
    /// 短い・英字なし・数字なし・確認用と不一致のパスワードは、それぞれのエラーになること（APIと同じルール）
    /// </summary>
    /// <param name="password">パスワード</param>
    /// <param name="confirm">確認用パスワード</param>
    /// <param name="expected">出るはずのメッセージ</param>
    [Theory]
    [InlineData("pass1", "pass1", "パスワードは8文字以上にしてください")]
    [InlineData("12345678", "12345678", "パスワードに英字を含めてください")]
    [InlineData("password", "password", "パスワードに数字を含めてください")]
    [InlineData("password1", "password2", "パスワードが一致しません")]
    public void RegisterForm_PasswordRules_HasErrors(string password, string confirm, string expected)
    {
        // Act（実行）
        List<ValidationResult> errors = Validate(new RegisterForm
        {
            Email = "user@example.com",
            Password = password,
            ConfirmPassword = confirm,
        });

        // Assert（検証）
        Assert.Contains(expected, errors.Select(e => e.ErrorMessage));
    }

    /// <summary>
    /// メールアドレスの形式が違うとエラーになること
    /// </summary>
    [Fact]
    public void LoginForm_InvalidEmail_HasError()
    {
        // Act（実行）
        List<ValidationResult> errors = Validate(new LoginForm { Email = "not-an-email", Password = "x" });

        // Assert（検証）
        ValidationResult error = Assert.Single(errors);
        Assert.Equal(nameof(LoginForm.Email), Assert.Single(error.MemberNames));
    }

    #endregion

    #region 共通メソッド

    /// <summary>
    /// 画面のフォームと同じしくみで入力チェック
    /// </summary>
    /// <param name="model">チェックするDTO</param>
    /// <returns>エラーの一覧</returns>
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    /// <summary>
    /// 正しい内容の種目を作成
    /// </summary>
    /// <returns>種目の登録内容</returns>
    private static SaveExerciseRequest CreateExercise()
    {
        return new SaveExerciseRequest
        {
            Name = "ベンチプレス",
            Category = Category.Free,
            BodyPart = BodyPart.Chest,
            DefaultSets = TestSets.Create(3, 10, 60),
            Url = "https://example.com",
        };
    }

    /// <summary>
    /// 指定した SetNumber のセットを持つ記録を作成
    /// </summary>
    /// <param name="setNumbers">セットの SetNumber</param>
    /// <returns>記録の更新内容</returns>
    private static UpdateRecordRequest CreateRecord(params int[] setNumbers)
    {
        return new UpdateRecordRequest
        {
            Sets = setNumbers.Select(n => new SetRequest { SetNumber = n, Reps = 10, Weight = 60 }).ToList(),
        };
    }

    #endregion
}
