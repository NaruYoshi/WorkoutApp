using Microsoft.AspNetCore.Mvc;
using WorkoutApp.Api.Models;
using WorkoutApp.Api.Services;

namespace WorkoutApp.Api.Controllers;

/// <summary>
/// トレーニング記録のAPI
/// </summary>
/// <param name="service">トレーニング記録の管理機能（DIで自動的に渡される）</param>
[ApiController]
// URLの共通部分
// [controller] は、クラス名から Controller を除いた部分に置換される(api/WorkoutSets)
// 各メソッドの [HttpGet] [HttpPost] などに書いたパスは、この後ろに / でつながる
[Route("api/[controller]")]
public class WorkoutSetsController(IWorkoutSetService service) : ControllerBase
{
    #region 取得
    
    /// <summary>
    /// トレーニング記録の一覧を取得
    /// </summary>
    /// <returns>すべてのトレーニング記録</returns>
    // GET api/WorkoutSets
    [HttpGet]
    public ActionResult<IEnumerable<WorkoutSet>> GetAll()
    {
        return Ok(service.GetAll());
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
        WorkoutSet? set = service.GetById(id);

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
    /// <param name="request">登録内容(IDは自動生成)</param>
    /// <returns>IDが振られた登録済み記録</returns>
    [HttpPost]
    public ActionResult<WorkoutSet> Create(CreateWorkoutSetRequest request)
    {
        // サービスに登録を依頼(IDはサービス側で採番)
        WorkoutSet set = service.Create(request);

        // 201 Created・取得先URL・登録した記録を返却
        // 取得先URLは POST のURLへの付け足しではなく、GetById のルート（api/WorkoutSets/{id}）から組み立て
        // そのため GetById のURLを変えても、ここは修正不要
        return CreatedAtAction(nameof(GetById), new { id = set.Id }, set);
    }

    #endregion
}