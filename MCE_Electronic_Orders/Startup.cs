using MCE_Electronic_Orders.Controllers;
using MCE_Electronic_Orders.CustomPolicy;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using System;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace MCE_Electronic_Orders
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // 1️⃣ ConfigureServices
        public void ConfigureServices(IServiceCollection services)
        {
            // DB check
            services.AddScoped<DatabaseConnectionChecker>();

            // لدعم اللغة العربية
            services.AddSingleton<HtmlEncoder>(
                HtmlEncoder.Create(allowedRanges: new[] { UnicodeRanges.BasicLatin, UnicodeRanges.Arabic })
            );

            // إعدادات رفع الملفات الكبيرة
            services.Configure<FormOptions>(options =>
            {
                options.ValueLengthLimit = int.MaxValue;
                options.MultipartBodyLengthLimit = 104857600; // 100 MB
                options.MultipartHeadersLengthLimit = int.MaxValue;
                options.BufferBodyLengthLimit = int.MaxValue;
                options.MemoryBufferThreshold = int.MaxValue;
                options.MultipartBoundaryLengthLimit = int.MaxValue;
            });

            // إعدادات IIS للملفات الكبيرة
            services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 104857600; // 100 MB
            });

            // قواعد البيانات
            services.AddDbContext<AppIdentityDbContext>(options =>
                options.UseOracle(Configuration.GetConnectionString("DefaultConnection"),
                    b => b.UseOracleSQLCompatibility("11"))
            );

            services.AddDbContext<ModelContext>(options =>
                options.UseOracle(Configuration.GetConnectionString("DefaultConnection"),
                    b => b.UseOracleSQLCompatibility("11"))
            );

            // Identity
            services.AddIdentity<AppUser, IdentityRole>()
                .AddEntityFrameworkStores<AppIdentityDbContext>()
                .AddDefaultTokenProviders();

            services.Configure<DataProtectionTokenProviderOptions>(opts =>
            {
                opts.TokenLifespan = TimeSpan.FromHours(10);
            });

            // إعدادات ملفات تعريف الارتباط
            services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = ".AspNetCore.Identity.Application";
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

            // تبسيط قيود كلمات المرور
            services.Configure<IdentityOptions>(opts =>
            {
                opts.Password.RequireDigit = false;
                opts.Password.RequiredLength = 1;
                opts.Password.RequireNonAlphanumeric = false;
                opts.Password.RequireUppercase = false;
                opts.Password.RequireLowercase = false;
                opts.Password.RequiredUniqueChars = 0;

                opts.User.RequireUniqueEmail = false;
                opts.User.AllowedUserNameCharacters = null;

                opts.Lockout.AllowedForNewUsers = false;
                opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(100);
                opts.Lockout.MaxFailedAccessAttempts = 100;
            });

            // صلاحيات مخصصة
            services.AddAuthorization(opts =>
            {
                opts.AddPolicy("AspManager", policy =>
                {
                    policy.RequireRole("Manager");
                    policy.RequireClaim("Coding-Skill", "ASP.NET Core MVC");
                });
                opts.AddPolicy("AllowTom", policy =>
                {
                    policy.AddRequirements(new AllowUserPolicy("rami_roosan07@yahoo.com"));
                });
                opts.AddPolicy("PrivateAccess", policy =>
                {
                    policy.AddRequirements(new AllowPrivatePolicy());
                });
            });

            services.AddTransient<IAuthorizationHandler, AllowUsersHandler>();
            services.AddTransient<IAuthorizationHandler, AllowPrivateHandler>();

            // Session
            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(8);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // Google Auth
            services.AddAuthentication().AddGoogle(opts =>
            {
                opts.ClientId = "717469225962-3vk00r8tglnbts1cgc4j1afqb358o8nj.apps.googleusercontent.com";
                opts.ClientSecret = "babQzWPLGwfOQVi0EYR-7Fbb";
                opts.SignInScheme = IdentityConstants.ExternalScheme;
            });

            // Controllers & Views
            services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                    options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore
                )
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.MaxDepth = 64;
                    options.JsonSerializerOptions.PropertyNamingPolicy = null;
                });

            services.AddRazorPages();
        }

        // 2️⃣ Configure
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // 1. HTTPS
            app.UseHttpsRedirection();

            // 2. Static files
            app.UseStaticFiles();

            // 3. Session
            app.UseSession();

            // 4. Routing
            app.UseRouting();

            // 5. Authentication & Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            // 6. Endpoints
            app.UseEndpoints(endpoints =>
            {
                // Login
                endpoints.MapControllerRoute(
                    name: "account_login",
                    pattern: "Account/Login",
                    defaults: new { controller = "Account", action = "Login" });

                // Access Denied
                endpoints.MapControllerRoute(
                    name: "account_access_denied",
                    pattern: "Account/AccessDenied",
                    defaults: new { controller = "Account", action = "AccessDenied" });

                // Razor Pages require auth
                endpoints.MapRazorPages().RequireAuthorization();

                // Default
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}")
                    .RequireAuthorization();

                // StoreCheckItemsReceived
                endpoints.MapControllerRoute(
                    name: "For_storecheckItemsReceived",
                    pattern: "{controller=StoreCheckItemsReceivedDtls}/{action=Create}/{seq?}/{Captureno?}/{result?}/{qty?}")
                    .RequireAuthorization();

                // Reports
                endpoints.MapControllerRoute(
                    name: "ForReports",
                    pattern: "{controller=Reports}/{action=Spend_Income_EL_Orders_Markets_RPT}/{no?}/{Checked_Markets?}")
                    .RequireAuthorization();
            });
        }
    }
}
