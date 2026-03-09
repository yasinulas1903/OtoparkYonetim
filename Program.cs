using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using OtoparkYonetim.Data;
using OtoparkYonetim.Services;

var builder = WebApplication.CreateBuilder(args);

// Npgsql 6.0+ için eski DateTime davranışını aktif eder (timestamp without time zone desteği için)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// Add services to the container.
// Email Service
builder.Services.Configure<OtoparkYonetim.Services.EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<OtoparkYonetim.Services.IEmailService, OtoparkYonetim.Services.EmailService>();

builder.Services.AddControllersWithViews();

// 1. PostgreSQL DB Connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSql")));

// 2. Iyzico Options & Service
var iyzicoOptions = new Iyzipay.Options();
builder.Configuration.GetSection("Iyzico").Bind(iyzicoOptions);
builder.Services.AddSingleton(iyzicoOptions);
builder.Services.AddScoped<IPaymentService, PaymentService>();

// 3. Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
