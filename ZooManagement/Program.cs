using Microsoft.Data.SqlClient;
using ZooManagement.Data;
using ZooManagement.Models;

var builder = WebApplication.CreateBuilder(args);

// mvc ayarları
builder.Services.AddControllersWithViews();

// sql bağlantısı için fabrikayı ekledik
builder.Services.AddSingleton<SqlConnectionFactory>();

// session (oturum) ayarları
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();



app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Landing}/{id?}");

app.Run();
