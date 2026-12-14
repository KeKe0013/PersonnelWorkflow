using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PersonnelWorkflow.Controllers;
using PersonnelWorkflow.Models;
using PersonnelWorkflow.Services;

var builder = WebApplication.CreateBuilder(args);

// 加入資料庫物件的DI注入
builder.Services.AddDbContext<dbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PersonnelWorkflowDb")));

builder.Services.AddScoped<IFundingService, FundingService>();
builder.Services.AddScoped<EmailService>();

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Session 過期時間
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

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

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Login}/{id?}");
app.UseSession(); // 啟用 Session 中介軟體
app.Run();
