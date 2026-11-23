using EFCoreMasteryLab.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<SqlTrace>();
builder.Services.AddSingleton<AuditingInterceptor>();
var database = builder.Configuration["LabDatabase"] ?? Path.Combine(builder.Environment.ContentRootPath, "efcore-lab.db");
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = database, ForeignKeys = true }.ToString())
        .AddInterceptors(services.GetRequiredService<AuditingInterceptor>())
        .LogTo(services.GetRequiredService<SqlTrace>().Write,
            [RelationalEventId.CommandExecuted, RelationalEventId.CommandError, RelationalEventId.TransactionStarted,
             RelationalEventId.TransactionCommitted, RelationalEventId.TransactionRolledBack],
            LogLevel.Debug));

var app = builder.Build();
// Keep reset, reads, and writes isolated from one another in this local teaching app.
var gate = new SemaphoreSlim(1);
app.Use(async (context, next) =>
{
    await gate.WaitAsync(context.RequestAborted);
    try { await next(); }
    finally { gate.Release(); }
});
app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Lab}/{action=Index}");
await using (var scope = app.Services.CreateAsyncScope())
    await SeedData.InitializeAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
app.Run();
