using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using WorkoutApp.Web;
using WorkoutApp.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API呼び出し用のHttpClientを登録
// ※APIのURLは wwwroot/appsettings.json の ApiBaseUrl から取得（公開時は設定だけ変更）
string apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("wwwroot/appsettings.json に ApiBaseUrl を設定してください");
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

// API呼び出しのクラスを登録（ページから @inject して使う）
builder.Services.AddScoped<ExerciseApiClient>();
builder.Services.AddScoped<RecordApiClient>();
builder.Services.AddScoped<CalendarApiClient>();

await builder.Build().RunAsync();
