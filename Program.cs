using MenuMint.Data;
using MenuMint.Data.Repositories;
using MenuMint.Interfaces;
using MenuMint.Models;
using MenuMint.Services;
using MenuMint.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// ---------- Database ----------
// Identity tables: Entity Framework Core
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Business tables: Dapper through a connection factory
builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

// ---------- Identity: users + roles, cookie authentication ----------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// A deactivated owner is signed out on the very next request (not after 30 minutes)
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/Logout";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.Name = "MenuMint.Auth";
});
// ---------- Session (in-memory store) ----------
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "MenuMint.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;                  // works without a cookie-consent banner
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});

// ---------- Repositories (interfaces in /Interfaces, implementations in /Data/Repositories) ----------
builder.Services.AddScoped<IRestaurantRepository, RestaurantRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IMenuItemRepository, MenuItemRepository>();
builder.Services.AddScoped<IPublicMenuRepository, PublicMenuRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();

// ---------- Services ----------
builder.Services.AddHttpContextAccessor();   // lets a service see the current user
builder.Services.AddScoped<ISlugService, SlugService>();
builder.Services.AddScoped<IImageStorageService, ImageStorageService>();
builder.Services.AddScoped<ICurrentRestaurantService, CurrentRestaurantService>();
builder.Services.AddScoped<IRestaurantSetupService, RestaurantSetupService>();
// ---------- SignalR (live menu) ----------
builder.Services.AddSignalR();
builder.Services.AddSingleton<IViewerTracker, ViewerTracker>();
builder.Services.AddScoped<IMenuNotifier, MenuNotifier>();


var app = builder.Build();

// ---------- HTTP pipeline ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseSession();

app.UseAuthentication();   // must come BEFORE UseAuthorization
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<MenuHub>("/hubs/menu");

// ---------- Startup: database, roles, admin, optional demo data (ONE block) ----------
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;

    await DbInitializer.InitializeAsync(sp);   // Identity migrations + business tables
    await IdentitySeeder.SeedAsync(sp);        // roles + default admin

    if (app.Configuration.GetValue<bool>("SeedDemoData"))
        await DemoDataSeeder.SeedAsync(sp);    // sample restaurants for the admin pages
}

app.Run();