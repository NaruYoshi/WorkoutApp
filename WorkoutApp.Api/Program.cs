using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Services;

var builder = WebApplication.CreateBuilder(args);

#region サービスの登録

builder.Services.AddControllers();

// アプリが生成するURLを小文字に統一（例：/api/exercises/1）
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// エラー応答を ASP.NET Core 標準の ProblemDetails 形式にする
builder.Services.AddProblemDetails();

// DBアクセス (WorkoutDbContext) を登録
// ※接続先は appsettings.json の ConnectionStrings:WorkoutDb から取得
builder.Services.AddDbContext<WorkoutDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("WorkoutDb")));

// 業務ルール（種目・記録・カレンダー）を登録
// ※リクエストごとに1つのインスタンスを作成（DbContext の寿命に合わせる）
builder.Services.AddScoped<IExerciseService, ExerciseService>();
builder.Services.AddScoped<IRecordService, RecordService>();
builder.Services.AddScoped<ICalendarService, CalendarService>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Blazor画面からの呼び出しを許可するCORSポリシーを登録
// ※ポートが違うと別オリジン扱いのため、許可するオリジンを明示
// ※許可するオリジンは appsettings.json の Cors:AllowedOrigins から取得（公開時は設定だけ変更）
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWeb", policy =>
    {
        policy.WithOrigins(allowedOrigins) // 許可するオリジン(Blazor画面)
              .AllowAnyHeader()             // Content-Typeなどのヘッダを許可
              .AllowAnyMethod();            // GET/POST/PUT/DELETEなどのHTTPメソッドを許可
    });
});

#endregion

var app = builder.Build();

#region リクエスト処理の流れ

// 想定外の例外は 500 と ProblemDetails を返す（例外の詳細は返さず、ログにだけ出力）
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// CORSポリシーを適用
app.UseCors("AllowWeb");

app.UseAuthorization();

app.MapControllers();

#endregion

app.Run();
