using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using WorkoutApp.Web;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API呼び出し用のHttpClientを登録
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5296/") });

await builder.Build().RunAsync();
