using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Models;

namespace WorkoutApp.Api.Data;

/// <summary>
/// トレーニング記録DBへのアクセスを提供するクラス
/// </summary>
/// <param name="options">接続先などのDB設定(DIで自動的に渡される)</param>
public class WorkoutDbContext(DbContextOptions<WorkoutDbContext> options) : DbContext(options)
{
    /// <summary>
    /// トレーニング記録テーブル
    /// </summary>
    public DbSet<WorkoutSet> WorkoutSets => Set<WorkoutSet>();
}