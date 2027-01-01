using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Api.Identity;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Validation;

var builder = WebApplication.CreateBuilder(args);

#region サービスの登録

builder.Services.AddControllers();

// アプリが生成するURLを小文字に統一（例：/api/exercises/1）
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// エラー応答を ASP.NET Core 標準の ProblemDetails 形式にする
builder.Services.AddProblemDetails();

// DBの接続文字列を取得
// ※接続先は appsettings.json の ConnectionStrings:WorkoutDb（本番は appsettings.Production.json）
// ※%HOME% などの環境変数を展開（Azure App Service では %HOME% が消えない保存場所 D:\home を指す）
string connectionString = Environment.ExpandEnvironmentVariables(
    builder.Configuration.GetConnectionString("WorkoutDb")
    ?? throw new InvalidOperationException("ConnectionStrings:WorkoutDb を設定してください"));

// DBファイルを置くフォルダがなければ作成（SQLite はファイルは作るが、フォルダは作らない）
string? dbDirectory = Path.GetDirectoryName(Path.GetFullPath(new SqliteConnectionStringBuilder(connectionString).DataSource));
if (!string.IsNullOrEmpty(dbDirectory))
{
    Directory.CreateDirectory(dbDirectory);
}

// DBアクセス (WorkoutDbContext) を登録
builder.Services.AddDbContext<WorkoutDbContext>(options => options.UseSqlite(connectionString));

// ログイン機能（ASP.NET Core Identity）を登録
// ※ユーザー情報は WorkoutDbContext と同じDB（AspNetUsers など）に保存
// ※MapIdentityApi 用のエンドポイント（登録・ログイン・更新など）とトークン認証も一緒に登録
builder.Services
    .AddIdentityApiEndpoints<IdentityUser>(options =>
    {
        // パスワードのルール（8文字以上・英字と数字を含む。英字のチェックは LetterPasswordValidator）
        options.Password.RequiredLength = AccountRules.PasswordMinLength;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        // 同じメールアドレスは1人だけ。確認メールは送らない
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = false;

        // 5回続けて間違えたら5分ロック（Identity の既定値を明示）
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<WorkoutDbContext>()
    .AddPasswordValidator<LetterPasswordValidator>()
    .AddErrorDescriber<JapaneseIdentityErrorDescriber>();

// トークンの有効期限（アクセストークン1時間・更新用トークン14日）
// ※更新用トークンは更新のたびに14日延びる（使い続ければログインし直し不要）
builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
{
    options.BearerTokenExpiration = TimeSpan.FromHours(1);
    options.RefreshTokenExpiration = TimeSpan.FromDays(14);
});

// 業務ルール（種目・記録・カレンダー）を登録
// ※リクエストごとに1つのインスタンスを作成（DbContext の寿命に合わせる）
builder.Services.AddScoped<IExerciseService, ExerciseService>();
builder.Services.AddScoped<IRecordService, RecordService>();
builder.Services.AddScoped<ICalendarService, CalendarService>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Blazor画面からの呼び出しを許可するCORSポリシーを登録
// ※ポートが違うと別オリジン扱いのため、許可するオリジンを明示
// ※許可するオリジンは Cors:AllowedOrigins から取得（開発は appsettings.Development.json、本番は appsettings.Production.json）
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

// ログイン状態の確認（トークンの読み取り）→ 権限の確認 の順に実行
app.UseAuthentication();
app.UseAuthorization();

// ログイン関連のAPI（/api/auth/register, /api/auth/login, /api/auth/refresh など）
app.MapGroup("/api/auth").MapIdentityApi<IdentityUser>();

// 種目・記録・カレンダーのAPIはログイン必須（未ログインは 401）
app.MapControllers().RequireAuthorization();

#endregion

#region 起動時の処理

// 起動時にマイグレーションを適用（Azure など、dotnet ef を手で実行できない環境向け。本番の設定だけ有効）
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using IServiceScope scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<WorkoutDbContext>().Database.Migrate();
}

#endregion

app.Run();
