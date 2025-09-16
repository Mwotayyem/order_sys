using MCE_Electronic_Orders.Controllers;
using MCE_Electronic_Orders.CustomPolicy;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.AspNetCore.Server.IISIntegration;
using Microsoft.AspNetCore.Server.Kestrel.Core;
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

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddScoped<DatabaseConnectionChecker>();
            services.AddSingleton<HtmlEncoder>(
                HtmlEncoder.Create(allowedRanges: new[] { UnicodeRanges.BasicLatin, UnicodeRanges.Arabic })
            );

            // إعدادات محسنة للرفع المجمع للكميات الكبيرة
            services.Configure<FormOptions>(options =>
            {
                options.ValueLengthLimit = int.MaxValue;
                options.MultipartBodyLengthLimit = 524288000; // 500 MB
                options.MultipartHeadersLengthLimit = int.MaxValue;
                options.MultipartBoundaryLengthLimit = int.MaxValue;
                options.KeyLengthLimit = int.MaxValue;
                options.ValueCountLimit = int.MaxValue;
                options.BufferBody = true;
                options.BufferBodyLengthLimit = 524288000; // 500 MB
            });

            services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 524288000; // 500 MB
                options.AllowSynchronousIO = true;
            });

            // إعدادات Kestrel للخادم المحلي
            services.Configure<KestrelServerOptions>(options =>
            {
                options.Limits.MaxRequestBodySize = 524288000; // 500 MB
                options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(10);
                options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(10);
            });

            // Oracle DbContexts مع تحسينات الأداء
            services.AddDbContext<AppIdentityDbContext>(options =>
                options.UseOracle(Configuration.GetConnectionString("DefaultConnection"),
                    b => {
                        b.UseOracleSQLCompatibility("11");
                        b.CommandTimeout(300); // 5 دقائق timeout
                    }));

            services.AddDbContext<ModelContext>(options =>
                options.UseOracle(Configuration.GetConnectionString("DefaultConnection"),
                    b => {
                        b.UseOracleSQLCompatibility("11");
                        b.CommandTimeout(300);
                    }));

            // Identity
            services.AddIdentity<AppUser, IdentityRole>()
                .AddEntityFrameworkStores<AppIdentityDbContext>()
                .AddDefaultTokenProviders();

            services.Configure<DataProtectionTokenProviderOptions>(opts =>
                opts.TokenLifespan = TimeSpan.FromHours(10));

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
                opts.Lockout.MaxFailedAccessAttempts = 100;
                opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(100);
            });

            // Authentication
            services.AddAuthentication(IISDefaults.AuthenticationScheme)
                .AddGoogle(opts =>
                {
                    opts.ClientId = "717469225962-3vk00r8tglnbts1cgc4j1afqb358o8nj.apps.googleusercontent.com";
                    opts.ClientSecret = "babQzWPLGwfOQVi0EYR-7Fbb";
                    opts.SignInScheme = IdentityConstants.ExternalScheme;
                });

            // Authorization Policies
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

            // الجلسة مع تحسينات
            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(8);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
            });

            // MVC + JSON مع تحسينات
            services.AddControllersWithViews(options =>
            {
                // زيادة حد الـ model binding للكميات الكبيرة
                options.ModelBinderProviders.Insert(0, new SimpleTypeModelBinderProvider());
            })
            .AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                options.SerializerSettings.MaxDepth = 64;
            });

            services.AddRazorPages();

            // إضافة خدمات الذاكرة المؤقتة
            services.AddMemoryCache();

            // إضافة HttpClient للطلبات الخارجية
            services.AddHttpClient();
        }
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseDeveloperExceptionPage();
                app.UseHsts();
            }

            app.UseStaticFiles();
            app.UseSession();

            app.UseRouting();

            app.UseAuthentication(); // 👈 يقرأ User من IIS أو Google
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "account_login",
                    pattern: "Account/Login",
                    defaults: new { controller = "Account", action = "Login" });

                endpoints.MapControllerRoute(
                    name: "account_access_denied",
                    pattern: "Account/AccessDenied",
                    defaults: new { controller = "Account", action = "AccessDenied" });

                endpoints.MapRazorPages().RequireAuthorization();

                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}")
                    .RequireAuthorization();
                endpoints.MapControllerRoute(
                    name: "For_storecheckItemsReceived",
                    pattern: "{controller=StoreCheckItemsReceivedDtls}/{action=Create}/{seq?}/{Captureno?}/{result?}/{qty?}")
                    .RequireAuthorization();

                endpoints.MapControllerRoute(
                    name: "ForReports",
                    pattern: "{controller=Reports}/{action=Spend_Income_EL_Orders_Markets_RPT}/{no?}/{Checked_Markets?}")
                    .RequireAuthorization();
            });
        }
    }
}
