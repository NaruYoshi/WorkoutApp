using Microsoft.AspNetCore.Mvc;
using WorkoutApp.Api.Models;

namespace WorkoutApp.Api.Controllers;

/// <summary>
/// トレーニング記録のAPI
/// </summary>
[ApiController]
// URLの共通部分
// [controller] は、クラス名から Controller を除いた部分に置換される(api/WorkoutSets)
// 各メソッドの [HttpGet] [HttpPost] などに書いたパスは、この後ろに / でつながる
[Route("api/[controller]")]
public class WorkoutSetsController : ControllerBase
{
    #region フィールド

    /// <summary>
    /// トレーニング記録の一覧
    /// </summary>
    private static readonly List<WorkoutSet> _sets = [];

    #endregion

    #region 取得
    
    /// <summary>
    /// トレーニング記録の一覧を取得
    /// </summary>
    /// <returns>すべてのトレーニング記録</returns>
    // GET api/WorkoutSets
    [HttpGet]
    public ActionResult<IEnumerable<WorkoutSet>> GetAll()
    {
        return Ok(_sets);
    }

    /// <summary>
    /// 指定IDのトレーニング記録を取得
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>指定IDの記録。存在しない場合は404ステータス</returns>
    [HttpGet("{id}")]
    public ActionResult<WorkoutSet> GetById(int id)
    {
        // IDが一致する記録を検索
        WorkoutSet? set = _sets.FirstOrDefault(s => s.Id == id);

        // 記録が見つからない場合は404 Not Foundを返却
        if (set is null)
        {
            return NotFound();
        }

        return Ok(set);
    }

    #endregion

    #region 登録

    /// <summary>
    /// トレーニング記録を登録
    /// </summary>
    /// <param name="set">登録する記録</param>
    /// <returns>登録した記録</returns>
    [HttpPost]
    public ActionResult<WorkoutSet> Create(WorkoutSet set)
    {
        // 記録をリストに追加
        _sets.Add(set);

        // 201 Created・取得先URL・登録した記録を返却
        // 取得先URLは POST のURLへの付け足しではなく、GetById のルート（api/WorkoutSets/{id}）から組み立て
        // そのため GetById のURLを変えても、ここは修正不要
        return CreatedAtAction(nameof(GetById), new { id = set.Id }, set);
    }

    #endregion
}