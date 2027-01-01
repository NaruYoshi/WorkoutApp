using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Entities;
using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Api.Data;

/// <summary>
/// トレーニング記録DBへのアクセスを提供するクラス
/// ※IdentityDbContext を継承し、ユーザー関連のテーブル（AspNetUsers など）も同じDBに作成
/// </summary>
/// <param name="options">接続先などのDB設定(DIで自動的に渡される)</param>
public class WorkoutDbContext(DbContextOptions<WorkoutDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    #region テーブル

    /// <summary>
    /// 種目テーブル
    /// </summary>
    public DbSet<Exercise> Exercises => Set<Exercise>();

    /// <summary>
    /// 種目の初期値のセットテーブル
    /// </summary>
    public DbSet<ExerciseDefaultSet> ExerciseDefaultSets => Set<ExerciseDefaultSet>();

    /// <summary>
    /// 記録テーブル
    /// </summary>
    public DbSet<WorkoutRecord> WorkoutRecords => Set<WorkoutRecord>();

    /// <summary>
    /// セットテーブル
    /// </summary>
    public DbSet<WorkoutRecordSet> WorkoutRecordSets => Set<WorkoutRecordSet>();

    #endregion

    #region テーブル定義

    /// <summary>
    /// テーブルの列・索引・外部キーを定義
    /// </summary>
    /// <param name="modelBuilder">テーブル定義の組み立て役</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 種目
        modelBuilder.Entity<Exercise>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(WorkoutLimits.NameMaxLength);

            // enum は数字ではなく文字列で保存（あとから enum の順番を変えてもデータが壊れない）
            entity.Property(e => e.Category).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.BodyPart).HasConversion<string>().HasMaxLength(20);

            entity.Property(e => e.Url).HasMaxLength(WorkoutLimits.UrlMaxLength);
            entity.Property(e => e.Memo).HasMaxLength(WorkoutLimits.MemoMaxLength);

            // 持ち主のユーザーへの外部キー
            // ※Restrict：種目を持っているユーザーの行は消せない（退会機能は対象外）
            entity.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ユーザーごと・区分ごとに種目一覧を取得するため索引を作成
            entity.HasIndex(e => new { e.UserId, e.Category });

            // 初期値のセットへの関連
            // ※Cascade：種目の行が消えれば初期値のセットも消える（種目は論理削除なので通常は消えない）
            entity.HasMany(e => e.DefaultSets)
                .WithOne()
                .HasForeignKey(s => s.ExerciseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 種目の初期値のセット
        modelBuilder.Entity<ExerciseDefaultSet>(entity =>
        {
            // 同じ種目の中に同じセット番号を2つ作れないよう一意索引を作成
            entity.HasIndex(s => new { s.ExerciseId, s.SetNumber }).IsUnique();
        });

        // 記録
        modelBuilder.Entity<WorkoutRecord>(entity =>
        {
            // 日付で検索するため索引を作成
            entity.HasIndex(r => r.Date);

            entity.Property(r => r.Url).HasMaxLength(WorkoutLimits.UrlMaxLength);
            entity.Property(r => r.Memo).HasMaxLength(WorkoutLimits.MemoMaxLength);

            // 種目への外部キー
            // ※Restrict：記録から使われている種目の行は物理削除できない（種目は論理削除だけ）
            entity.HasOne(r => r.Exercise)
                .WithMany()
                .HasForeignKey(r => r.ExerciseId)
                .OnDelete(DeleteBehavior.Restrict);

            // セットへの関連
            // ※Cascade：記録を消すとセットも一緒に消える
            entity.HasMany(r => r.Sets)
                .WithOne()
                .HasForeignKey(s => s.WorkoutRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // セット
        modelBuilder.Entity<WorkoutRecordSet>(entity =>
        {
            // 同じ記録の中に同じセット番号を2つ作れないよう一意索引を作成
            entity.HasIndex(s => new { s.WorkoutRecordId, s.SetNumber }).IsUnique();
        });
    }

    #endregion
}
