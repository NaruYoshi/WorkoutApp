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

    /// <inheritdoc />
    public WorkoutSet? Update(int id, UpdateWorkoutSetRequest request)
    {
        lock (_lock)
        {
            // IDが一致する記録の位置を検索
            int index = _sets.FindIndex(s => s.Id == id);

            // 見つからない場合はnullを返却
            if (index < 0)
            {
                return null;
            }

            // 値を変えたコピーを作成し、元の記録と入れ替え
            var updated = _sets[index] with
            {
                ExerciseName = request.ExerciseName,
                Weight = request.Weight,
                Reps = request.Reps
            };
            _sets[index] = updated;

            return updated;
        }
    }

    /// <inheritdoc />
    public bool Delete(int id)
    {
        lock (_lock)
        {
            // IDが一致する記録を削除し、1件以上削除できた場合は成功
            return _sets.RemoveAll(s => s.Id == id) > 0;
        }
    }

    #endregion
}