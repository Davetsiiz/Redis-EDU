using RedisDemo.Services;
using Scalar.AspNetCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// --- CORS ---
builder.Services.AddCors(options => options.AddPolicy("AllowAll", p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

// --- REDIS (Hata alsa da uygulama başlar) ---
builder.Services.AddSingleton<IConnectionMultiplexer>(sp => {
    var opts = new ConfigurationOptions { 
        EndPoints = { "localhost:1923" }, 
        AbortOnConnectFail = false, 
        ConnectTimeout = 3000 
    };
    return ConnectionMultiplexer.Connect(opts);
});

builder.Services.AddScoped<IRedisService, RedisService>();
builder.Services.AddStackExchangeRedisCache(o => { 
    o.Configuration = "localhost:1923"; 
    o.InstanceName = "RedisDemo_"; 
});

builder.Services.AddControllersWithViews();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseCors("AllowAll");

app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // http://localhost:5102/scalar/v1

}
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapControllers();
app.Run();
