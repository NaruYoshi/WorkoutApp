using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WorkoutApp.Api.Data;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// テスト用にアプリを起動するファクトリ（DBをメモリ上のSQLiteに差し替え）
/// </summary>
public class WorkoutApiFactory : WebApplicationFactory<Program>
{
    #region フィールド

    /// <summary>
    /// メモリ上のSQLite DBへの接続（閉じるとDBが消えるため、ファクトリが生きている間は開いたまま保持）
    /// </summary>
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    #endregion

    #region オーバーライド

    /// <summary>
    /// アプリの設定をテスト用に変更
    /// </summary>
    /// <param name="builder">アプリの組み立て設定</param>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Program.cs で登録した本物のDB設定（workout.db）を削除
            services.RemoveAll<IDbContextOptionsConfiguration<WorkoutDbContext>>();

            // メモリ上のSQLite DBを使うように登録し直し
            _connection.Open();
            services.AddDbContext<WorkoutDbContext>(options => options.UseSqlite(_connection));
        });
    }

    /// <summary>
    /// アプリ起動後にテーブルを作成
    /// </summary>
    /// <param name="builder">ホストの組み立て設定</param>
    /// <returns>起動したホスト</returns>
    protected override IHost CreateHost(IHostBuilder builder)
    {
        IHost host = base.CreateHost(builder);

        // メモリ上のDBにテーブルを作成
        using IServiceScope scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<WorkoutDbContext>().Database.EnsureCreated();

        return host;
    }

    /// <summary>
    /// 後片付け（接続を閉じてDBを破棄）
    /// </summary>
    /// <param name="disposing">破棄中かどうか</param>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }

    #endregion
}