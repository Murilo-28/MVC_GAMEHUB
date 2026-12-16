using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Localization;
using MVC_GAMEHUB.Hubs;
using MVC_GAMEHUB.Models;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não encontrada.");

builder.Services.AddDbContext<Contexto>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var cultureInfo = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

var app = builder.Build();

using (var escopo = app.Services.CreateScope())
{
    try
    {
        var db = escopo.ServiceProvider.GetRequiredService<Contexto>();
        var config = escopo.ServiceProvider.GetRequiredService<IConfiguration>();
        await AdminPadrao.GarantirAsync(db, config);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Não foi possível garantir o administrador padrão.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Logins/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultureInfo),
    SupportedCultures = new[] { cultureInfo },
    SupportedUICultures = new[] { cultureInfo }
});

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();

app.MapHub<ChatHub>("/hubs/chat");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Jogos}/{action=Loja}/{id?}"
).WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Logins}/{action=TelaDeLogin}/{id?}"
).WithStaticAssets();

app.Run();