using WorkoutApp.Api.Models;

namespace WorkoutApp.Api.Services;

/// <summary>
/// メモリでトレーニング記録を管理するクラス
/// </summary>
public class InMemoryWorkoutSetService : IWorkoutSetService
{
    #region フィールド

    /// <summary>
    /// トレーニング記録の一覧
    /// </summary>
    private readonly List<WorkoutSet> _sets = [];

    /// <summary>
    /// 次に登録されるトレーニング記録ID
    /// </summary>
    private int _nextId = 1;

    /// <summary>
    /// 同時アクセス対策用のロックオブジェクト
    /// </summary>
    private readonly Lock _lock = new();

    #endregion

    #region 公開メソッド

    /// <inheritdoc />
    public IReadOnlyList<WorkoutSet> GetAll()
    {
        // 同時アクセス対策のためロックを取得
        lock (_lock)
        {
            // 呼び出し元で変更されないようにコピーを返却
            return _sets.ToList();
        }
    }

    /// <inheritdoc />
    public WorkoutSet? GetById(int id)
    {
        lock (_lock)
        {
            // IDが一致する記録を検索
            return _sets.FirstOrDefault(x => x.Id == id);
        }
    }

    /// <inheritdoc />
    public WorkoutSet Create(CreateWorkoutSetRequest request)
    {
        lock (_lock)
        {
            // IDを振って記録を作成
            var set = new WorkoutSet(_nextId++, request.ExerciseName, request.Weight, request.Reps);

            // 記録をリストに追加
            _sets.Add(set);

            return set;
        }
    }

    #endregion
}