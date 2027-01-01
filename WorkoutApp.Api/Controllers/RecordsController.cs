using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using WorkoutApp.Api.Identity;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Api.Controllers;

/// <summary>
/// 記録のAPI（/api/records）
/// ※入力チェックのエラーは [ApiController] が自動で 400 を返す
/// </summary>
/// <param name="service">記録の管理機能 (DIで自動的に渡される)</param>
[ApiController]
[Route("api/[controller]")]
public class RecordsController(IRecordService service) : ControllerBase
{
    #region 取得

    /// <summary>
    /// その日の記録一覧を取得（登録順）
    /// 例：GET /api/records?date=2026-12-28
    /// </summary>
    /// <param name="date">日付（必須、yyyy-MM-dd）</param>
    /// <returns>200 と記録の一覧</returns>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecordSummaryResponse>>> GetList(
        [FromQuery, Required(ErrorMessage = "日付を指定してください")] DateOnly? date)
    {
        return Ok(await service.GetListByDateAsync(User.GetUserId(), date!.Value));
    }

    /// <summary>
    /// 記録を1件、セットと一緒に取得
    /// 例：GET /api/records/1
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>200 と記録の詳細、なければ 404</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RecordDetailResponse>> GetById(int id)
    {
        RecordDetailResponse? record = await service.GetByIdAsync(User.GetUserId(), id);
        return record is null ? NotFound() : Ok(record);
    }

    #endregion

    #region 登録

    /// <summary>
    /// 種目から記録を追加
    /// 例：POST /api/records
    /// </summary>
    /// <param name="request">日付と種目ID</param>
    /// <returns>201 と記録の詳細、種目がない・削除済みなら 400</returns>
    [HttpPost]
    public async Task<ActionResult<RecordDetailResponse>> Create(CreateRecordRequest request)
    {
        RecordDetailResponse? created = await service.CreateAsync(User.GetUserId(), request);

        // 種目がない・削除済みの場合は、入力エラーと同じ形（項目ごとのエラー文）で 400 を返す
        if (created is null)
        {
            ModelState.AddModelError(nameof(CreateRecordRequest.ExerciseId), "種目が見つかりません。削除された可能性があります");
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    #endregion

    #region 更新

    /// <summary>
    /// 記録とセットをまとめて更新
    /// 例：PUT /api/records/1
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <param name="request">更新内容</param>
    /// <returns>204、重量が足りなければ 400、なければ 404</returns>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateRecordRequest request)
    {
        UpdateRecordResult result = await service.UpdateAsync(User.GetUserId(), id, request);

        switch (result)
        {
            case UpdateRecordResult.NotFound:
                return NotFound();

            case UpdateRecordResult.WeightRequired:
                // 種目の区分によるチェックのため、サービスの結果を見て 400 を返す
                ModelState.AddModelError(nameof(UpdateRecordRequest.Sets), "重量を入力してください（自重の種目だけ空欄にできます）");
                return ValidationProblem(ModelState);

            default:
                return NoContent();
        }
    }

    #endregion

    #region 削除

    /// <summary>
    /// 記録を削除（セットも一緒に削除）
    /// 例：DELETE /api/records/1
    /// </summary>
    /// <param name="id">記録ID</param>
    /// <returns>204、なければ 404</returns>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await service.DeleteAsync(User.GetUserId(), id);
        return deleted ? NoContent() : NotFound();
    }

    #endregion
}
