using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace WorkoutApp.Web.Components;

/// <summary>
/// APIが返した項目ごとのエラー文を、フォームの入力欄の下に表示する部品
/// ※EditForm の中に置き、@ref で受け取って DisplayErrors を呼ぶ
/// </summary>
public sealed class ServerValidator : ComponentBase, IDisposable
{
    #region フィールド

    /// <summary>
    /// APIのエラー文を入れておく場所
    /// </summary>
    private ValidationMessageStore? _messageStore;

    #endregion

    #region パラメーター

    /// <summary>
    /// 親の EditForm のフォーム状態（EditForm から自動的に渡される）
    /// </summary>
    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    #endregion

    #region 公開メソッド

    /// <summary>
    /// APIのエラー文をフォームに表示
    /// </summary>
    /// <param name="errors">項目名とエラー文の辞書（キーがフォームの項目名と同じなら、その入力欄の下に表示）</param>
    public void DisplayErrors(IReadOnlyDictionary<string, string[]> errors)
    {
        if (CurrentEditContext is null || _messageStore is null)
        {
            return;
        }

        // 項目名をフォームの項目に対応づけてエラー文を追加
        foreach ((string field, string[] messages) in errors)
        {
            _messageStore.Add(CurrentEditContext.Field(field), messages);
        }

        // 表示を更新
        CurrentEditContext.NotifyValidationStateChanged();
    }

    /// <summary>
    /// 後片付け（イベントの登録を解除）
    /// </summary>
    public void Dispose()
    {
        if (CurrentEditContext is not null)
        {
            CurrentEditContext.OnValidationRequested -= HandleValidationRequested;
            CurrentEditContext.OnFieldChanged -= HandleFieldChanged;
        }
    }

    #endregion

    #region ライフサイクル

    /// <summary>
    /// 初期化（EditForm の中に置かれているかを確認し、イベントを登録）
    /// </summary>
    protected override void OnInitialized()
    {
        if (CurrentEditContext is null)
        {
            throw new InvalidOperationException($"{nameof(ServerValidator)} は EditForm の中に置いてください");
        }

        _messageStore = new ValidationMessageStore(CurrentEditContext);

        // もう一度送信するときは、前回のAPIのエラー文を消す
        CurrentEditContext.OnValidationRequested += HandleValidationRequested;

        // 入力し直した項目は、その項目のAPIのエラー文を消す
        CurrentEditContext.OnFieldChanged += HandleFieldChanged;
    }

    #endregion

    #region イベント処理

    /// <summary>
    /// 送信前の入力チェックで、APIのエラー文をすべて消す
    /// </summary>
    /// <param name="sender">イベントの送り元</param>
    /// <param name="e">イベントの情報</param>
    private void HandleValidationRequested(object? sender, ValidationRequestedEventArgs e)
    {
        _messageStore?.Clear();
    }

    /// <summary>
    /// 項目が変わったら、その項目のAPIのエラー文を消す
    /// </summary>
    /// <param name="sender">イベントの送り元</param>
    /// <param name="e">変わった項目の情報</param>
    private void HandleFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        _messageStore?.Clear(e.FieldIdentifier);
    }

    #endregion
}
