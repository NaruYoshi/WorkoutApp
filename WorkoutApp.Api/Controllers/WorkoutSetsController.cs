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
    public async Task<ActionResult<IEnumerable<WorkoutSet>>> GetAll()
    {
        return Ok(await service.GetAllAsync());
    }

    /// <summary>
    /// 指定IDのトレーニング記録を取得
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>指定IDの記録。存在しない場合は404ステータス</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<WorkoutSet>> GetById(int id)
    {
        // IDが一致する記録を検索
        WorkoutSet? set = await service.GetByIdAsync(id);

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
    public async Task<ActionResult<WorkoutSet>> Create(CreateWorkoutSetRequest request)
    {
        // サービスに登録を依頼(IDはサービス側で採番)
        WorkoutSet set = await service.CreateAsync(request);

        // 201 Created・取得先URL・登録した記録を返却
        // 取得先URLは POST のURLへの付け足しではなく、GetById のルート（api/WorkoutSets/{id}）から組み立て
        // そのため GetById のURLを変えても、ここは修正不要
        return CreatedAtAction(nameof(GetById), new { id = set.Id }, set);
    }

    #endregion

    #region 更新

    /// <summary>
    /// 指定IDのトレーニング記録を更新
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <param name="request">更新内容</param>
    /// <returns>更新後の記録。存在しない場合は404ステータス</returns>
    // PUT api/WorkoutSets/{id}
    [HttpPut("{id}")]
    public async Task<ActionResult<WorkoutSet>> Update(int id, UpdateWorkoutSetRequest request)
    {
        // サービスに更新を依頼
        WorkoutSet? updated = await service.UpdateAsync(id, request);

        // 記録が見つからない場合は404 Not Foundを返却
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(updated);
    }

    #endregion

    #region 削除

    /// <summary>
    /// 指定IDのトレーニング記録を削除
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>削除できた場合は204ステータス。存在しない場合は404ステータス</returns>
    // DELETE api/WorkoutSets/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        // 削除時に記録が見つからない場合は404 Not Foundを返却
        if (!await service.DeleteAsync(id))
        {
            return NotFound();
        }

        // 削除成功時は、返すデータがないため204 No Contentを返却
        return NoContent();
    }

    #endregion
}