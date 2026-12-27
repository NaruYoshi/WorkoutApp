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

// Blazor画面からの呼び出しを許可するCORSポリシーを登録
// ※ポートが違うと別オリジン扱いのため、許可するオリジンを明示
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWeb", policy =>
    {
        policy.WithOrigins("http://localhost:5187") // 許可するオリジン(Blazor画面)
              .AllowAnyHeader()                     // Content-Typeなどのヘッダを許可
              .AllowAnyMethod();                    // GET/POST/PUT/DELETEなどのHTTPメソッドを許可
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// CORSポリシーを適用
app.UseCors("AllowWeb");

app.UseAuthorization();

app.MapControllers();

app.Run();
