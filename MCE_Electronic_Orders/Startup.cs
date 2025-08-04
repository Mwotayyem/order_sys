using MCE_Electronic_Orders.Controllers;
using MCE_Electronic_Orders.CustomPolicy;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddScoped<DatabaseConnectionChecker>();
            services.AddSingleton<HtmlEncoder>(HtmlEncoder.Create(allowedRanges: new[] { UnicodeRanges.BasicLatin, UnicodeRanges.Arabic }));

            // ===== إعدادات محسنة لرفع الملفات والطلبات الكبيرة =====
            services.Configure<FormOptions>(options =>
            {
                options.ValueCountLimit = 10000; // إضافة جديدة
                options.ValueLengthLimit = int.MaxValue;
                options.MultipartBodyLengthLimit = 104857600; // 100 MB
                options.MultipartHeadersLengthLimit = int.MaxValue;
                options.BufferBodyLengthLimit = int.MaxValue;
                options.MemoryBufferThreshold = int.MaxValue;
                options.MultipartBoundaryLengthLimit = int.MaxValue;
            });

            // إعدادات MVC محسنة
            services.Configure<MvcOptions>(options =>
            {
                options.MaxModelBindingCollectionSize = 10000; // إضافة جديدة
            });

            // إعداد Kestrel لدعم الملفات الكبيرة
            services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 104857600; // 100 MB للـ IIS
            });

            // إعدادات Kestrel Server
            services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(options =>
            {
                options.Limits.MaxRequestBodySize = 104857600; // 100 MB
                options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(10);
                options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(10);
            });
            // ===== نهاية إعدادات رفع الملفات =====

            services.AddDbContext<AppIdentityDbContext>(options =>
               options.UseOracle(
                   Configuration.GetConnectionString("DefaultConnection"), b =>
                   {
                       b.UseOracleSQLCompatibility("11");
                       b.CommandTimeout(300); // 5 دقائق timeout لقاعدة البيانات
                   }));

            services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
                    options.SerializerSettings.MaxDepth = 64; // إضافة حد أقصى للعمق
                });

            services.AddDbContext<ModelContext>(options =>
               options.UseOracle(
                     Configuration.GetConnectionString("DefaultConnection"), b =>
                     {
                         b.UseOracleSQLCompatibility("11");
                         b.CommandTimeout(300); // 5 دقائق timeout لقاعدة البيانات
                     }));

            services.AddControllers(options =>
            {
                options.MaxIAsyncEnumerableBufferLimit = 10000;
                // إضافة timeout للـ actions
            }).AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.MaxDepth = 64;
                options.JsonSerializerOptions.PropertyNamingPolicy = null;
            });

            services.AddIdentity<AppUser, IdentityRole>().AddEntityFrameworkStores<AppIdentityDbContext>().AddDefaultTokenProviders();

            services.Configure<DataProtectionTokenProviderOptions>(opts => opts.TokenLifespan = TimeSpan.FromHours(10));

            services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = ".AspNetCore.Identity.Application";
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
            });

            services.AddAuthorization(opts =>
            {
                opts.AddPolicy("AspManager", policy =>
                {
                    policy.RequireRole("Manager");
                    policy.RequireClaim("Coding-Skill", "ASP.NET Core MVC");
                });
            });

            services.AddTransient<IAuthorizationHandler, AllowUsersHandler>();
            services.AddAuthorization(opts =>
            {
                opts.AddPolicy("AllowTom", policy =>
                {
                    policy.AddRequirements(new AllowUserPolicy("rami_roosan07@yahoo.com"));
                });
            });

            services.AddTransient<IAuthorizationHandler, AllowPrivateHandler>();
            services.AddAuthorization(opts =>
            {
                opts.AddPolicy("PrivateAccess", policy =>
                {
                    policy.AddRequirements(new AllowPrivatePolicy());
                });
            });

            // إعدادات الجلسة المحسنة
            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30); // 30 دقيقة كما هو مطلوب
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
                options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
            });

            services.AddAuthentication().AddGoogle(opts =>
            {
                opts.ClientId = "717469225962-3vk00r8tglnbts1cgc4j1afqb358o8nj.apps.googleusercontent.com";
                opts.ClientSecret = "babQzWPLGwfOQVi0EYR-7Fbb";
                opts.SignInScheme = IdentityConstants.ExternalScheme;
            });

            services.Configure<IdentityOptions>(opts =>
            {
                opts.Lockout.AllowedForNewUsers = true;
                opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(100);
                opts.Lockout.MaxFailedAccessAttempts = 3;
            });

            // إعدادات HTTP Client مع Timeout
            services.AddHttpClient("default", client =>
            {
                client.Timeout = TimeSpan.FromMinutes(10);
            });

            services.AddRazorPages();

            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                TypeNameHandling = Newtonsoft.Json.TypeNameHandling.None,
                MaxDepth = 64 // إضافة حد أقصى للعمق
            };
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseDeveloperExceptionPage();
                //app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            // إضافة middleware للتحكم في timeout الطلبات
            app.Use(async (context, next) =>
            {
                // تعيين timeout لكل طلب = 10 دقائق
                using (var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(10)))
                {
                    context.RequestAborted = cts.Token;
                    try
                    {
                        await next();
                    }
                    catch (System.Threading.Tasks.TaskCanceledException) when (cts.Token.IsCancellationRequested)
                    {
                        context.Response.StatusCode = 408; // Request Timeout
                        await context.Response.WriteAsync("انتهت مهلة الطلب - يرجى المحاولة مرة أخرى");
                    }
                }
            });

            // إضافة middleware لمعالجة الطلبات الكبيرة
            app.Use(async (context, next) =>
            {
                // التحقق من حجم الطلب
                if (context.Request.ContentLength > 104857600) // 100 MB
                {
                    context.Response.StatusCode = 413; // Payload Too Large
                    await context.Response.WriteAsync("حجم الطلب كبير جداً");
                    return;
                }
                await next();
            });

            app.UseStaticFiles();
            app.UseSession();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers().RequireAuthorization();
                endpoints.MapRazorPages();

                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");

                endpoints.MapControllerRoute(
                    name: "For_storecheckItemsReceived",
                    pattern: "{controller=StoreCheckItemsReceivedDtls}/{action=Create}/{seq?}/{Captureno?}/{result?}/{qty?}");

                endpoints.MapControllerRoute(
                    name: "ForReports",
                    pattern: "{controller=Reports}/{action=Spend_Income_EL_Orders_Markets_RPT}/{no?}/{Checked_Markets?}");

                // إضافة endpoint للتحقق من صحة السيرفر
                endpoints.Map("/health", async context =>
                {
                    await context.Response.WriteAsync("OK");
                });
            });
        }
    }
}