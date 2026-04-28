using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Services;
using OfficeOpenXml;
using DinkToPdf;
using DinkToPdf.Contracts;


var builder = WebApplication.CreateBuilder(args);


// Настройка Kestrel для доступа по локальному IP
//builder.WebHost.ConfigureKestrel(options =>
//{
//    options.ListenAnyIP(5296); // домен не дома
//    options.ListenAnyIP(7109);  // HTTP
//    options.ListenAnyIP(7108, listenOptions =>
//    {
//        listenOptions.UseHttps(); // HTTPS (потребуется сертификат)
//    });
//});
builder.Services.AddSingleton(typeof(IConverter), new SynchronizedConverter(new PdfTools()));

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add DbContext
builder.Services.AddDbContext<PetShopDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Session
builder.Services.AddScoped<LoginAttemptService>();
builder.Services.AddScoped<BusinessSettingsService>();
builder.Services.AddScoped<FinancialService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<ClientService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<PromoCodeService>();
builder.Services.AddScoped<ViewHistoryService>();
builder.Services.AddScoped<CookieCartService>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Инициализация базы данных
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<PetShopDbContext>();
        DbInitializer.Initialize(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred creating the DB.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();