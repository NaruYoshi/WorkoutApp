using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using WorkoutApp.Web;
using WorkoutApp.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// APIのURL
// ※wwwroot/appsettings.json の ApiBaseUrl から取得（公開時は設定だけ変更）
string apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("wwwroot/appsettings.json に ApiBaseUrl を設定してください");
var apiBaseUri = new Uri(apiBaseUrl);

#region ログイン

// ログイン情報の保存先（localStorage）
builder.Services.AddScoped<AuthTokenStore>();

// ログイン関連のAPI（トークンを付けない専用の HttpClient を使う）
builder.Services.AddScoped(sp => new AuthApiClient(
    new HttpClient { BaseAddress = apiBaseUri },
    sp.GetRequiredService<ILogger<AuthApiClient>>()));

// APIを呼ぶたびにアクセストークンを付ける処理
builder.Services.AddScoped<AuthMessageHandler>();

// ログイン状態を画面に伝える仕組み（AuthorizeRouteView・AuthorizeView が使う）
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<TokenAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<TokenAuthenticationStateProvider>());

#endregion

#region API呼び出し

// API呼び出し用の HttpClient を登録（アクセストークンを付ける処理を通して送る）
builder.Services.AddScoped(sp =>
{
    AuthMessageHandler handler = sp.GetRequiredService<AuthMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler) { BaseAddress = apiBaseUri };
});

// API呼び出しのクラスを登録（ページから @inject して使う）
builder.Services.AddScoped<ExerciseApiClient>();
builder.Services.AddScoped<RecordApiClient>();
builder.Services.AddScoped<CalendarApiClient>();

#endregion

await builder.Build().RunAsync();
