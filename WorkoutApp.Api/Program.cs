using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

// アプリが生成するURLを小文字に統一（例：/api/workoutsets/1）
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// DBアクセス (WorkoutDbContext) を登録
// ※接続先は appsettings.json の ConnectionStrings:WorkoutDb から取得
builder.Services.AddDbContext<WorkoutDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("WorkoutDb")));

// トレーニング記録の管理機能を登録
// ※リクエストごとに1つのインスタンスを作成（DbContext の寿命に合わせる）
builder.Services.AddScoped<IWorkoutSetService, DbWorkoutSetService>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
