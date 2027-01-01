using Microsoft.AspNetCore.Mvc;
using WorkoutApp.Api.Identity;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Api.Controllers;

/// <summary>
/// 種目のAPI（/api/exercises）
/// ※入力チェックのエラーは [ApiController] が自動で 400 を返す
/// </summary>
/// <param name="service">種目の管理機能 (DIで自動的に渡される)</param>
[ApiController]
[Route("api/[controller]")]
public class ExercisesController(IExerciseService service) : ControllerBase
{
    #region 取得

    /// <summary>
    /// 種目の一覧を取得（削除済みを除く、登録順）
    /// 例：GET /api/exercises?category=Free
    /// </summary>
    /// <param name="category">絞り込む区分（省略時は全区分。enum にない値は 400）</param>
    /// <returns>200 と種目の一覧</returns>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExerciseResponse>>> GetList([FromQuery] Category? category)
    {
        return Ok(await service.GetListAsync(User.GetUserId(), category));
    }

    /// <summary>
    /// 種目を1件取得
    /// 例：GET /api/exercises/1
    /// </summary>
    /// <param name="id">種目ID</param>
    /// <returns>200 と種目、ない・削除済みなら 404</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExerciseResponse>> GetById(int id)
    {
        ExerciseResponse? exercise = await service.GetByIdAsync(User.GetUserId(), id);
        return exercise is null ? NotFound() : Ok(exercise);
    }

    #endregion

    #region 登録

    /// <summary>
    /// 種目を登録
    /// 例：POST /api/exercises
    /// </summary>
    /// <param name="request">登録内容</param>
    /// <returns>201 と登録した種目（Location ヘッダーに取得先URL）</returns>
    [HttpPost]
    public async Task<ActionResult<ExerciseResponse>> Create(SaveExerciseRequest request)
    {
        ExerciseResponse created = await service.CreateAsync(User.GetUserId(), request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    #endregion

    #region 更新

    /// <summary>
    /// 種目を更新
    /// 例：PUT /api/exercises/1
    /// </summary>
    /// <param name="id">種目ID</param>
    /// <param name="request">更新内容</param>
    /// <returns>204、ない・削除済みなら 404</returns>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveExerciseRequest request)
    {
        bool updated = await service.UpdateAsync(User.GetUserId(), id, request);
        return updated ? NoContent() : NotFound();
    }

    #endregion

    #region 削除

    /// <summary>
    /// 種目を削除（論理削除。過去の記録は残る）
    /// 例：DELETE /api/exercises/1
    /// </summary>
    /// <param name="id">種目ID</param>
    /// <returns>204、ない・削除済みなら 404</returns>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await service.DeleteAsync(User.GetUserId(), id);
        return deleted ? NoContent() : NotFound();
    }

    #endregion
}
