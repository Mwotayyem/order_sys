using MCE_Electronic_Orders.Controllers;
using MCE_Electronic_Orders.CustomPolicy;
using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders.Services;
using MCE_Electronic_Orders.Interfaces;
using MCE_Electronic_Orders.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features; // إضافة هذا
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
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
            
            // تسجيل خدمة OTP
            services.AddHttpClient();
            services.AddMemoryCache();
            services.AddScoped<MCE_Electronic_Orders.Services.IOtpService, MCE_Electronic_Orders.Services.OtpService>();
            
            // تسجيل خدمة EmailHelper
            services.AddScoped<EmailHelper>();
            
            // تسجيل خدمات CharityCard
            services.AddScoped<ICharityCardRepository, CharityCardRepository>();
            services.AddScoped<ICharityCardService, CharityCardService>();
            services.AddScoped<IDemoService, DemoService>();
            
           
            
            services.AddSingleton<HtmlEncoder>(HtmlEncoder.Create(allowedRanges: new[] { UnicodeRanges.BasicLatin, UnicodeRanges.Arabic }));

            // ===== إضافة إعدادات رفع الملفات =====
            services.Configure<FormOptions>(options =>
            {
                options.ValueLengthLimit = int.MaxValue;
                options.ValueCountLimit = int.MaxValue; // ✅ دعم 1000+ حقل (itemCode) في الـ Form
                options.MultipartBodyLengthLimit = 524288000; // 500 MB - لدعم رفع كميات كبيرة من الصور
                options.MultipartHeadersLengthLimit = int.MaxValue;
                options.BufferBodyLengthLimit = int.MaxValue;
                options.MemoryBufferThreshold = int.MaxValue;
                options.MultipartBoundaryLengthLimit = int.MaxValue;
            });

            // إعداد Kestrel لدعم الملفات الكبيرة
            services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 524288000; // 500 MB للـ IIS
            });
            // ===== نهاية إعدادات رفع الملفات =====

            services.AddDbContext<AppIdentityDbContext>(options =>
               options.UseOracle(
                   Configuration.GetConnectionString("DefaultConnection"), b => b.UseOracleSQLCompatibility("11")));

            services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                    options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore
                );

            services.AddDbContext<ModelContext>(options =>
               options.UseOracle(
                     Configuration.GetConnectionString("DefaultConnection"), b => b.UseOracleSQLCompatibility("11")));
            services.AddControllers(options =>
            {
                options.MaxIAsyncEnumerableBufferLimit = 10000; // حسب الحاجة
            }).AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.MaxDepth = 64;
            });
            // إضافة Windows Authentication
            //services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
            //    .AddNegotiate();

            services.AddAuthorization(options =>
            {
                options.FallbackPolicy = options.DefaultPolicy;
            });
            //services.AddDbContext<AppIdentityDbContext>(options => options.UseSqlServer(Configuration["ConnectionStrings:DefaultConnection"]));
            services.AddIdentity<AppUser, IdentityRole>().AddEntityFrameworkStores<AppIdentityDbContext>().AddDefaultTokenProviders();
            services.Configure<DataProtectionTokenProviderOptions>(opts => opts.TokenLifespan = TimeSpan.FromHours(10));

            // ملاحظة: لا نضبط SecurityStampValidatorOptions.ValidationInterval — نترك الافتراضي (30 دقيقة).
            // فاصل قصير (مثل 30 ثانية) يجبر Identity على الاستعلام من قاعدة البيانات كل طلب تقريباً
            // فيستنزف connection pool على الإنتاج ويسبب: "Pooled connection request timed out".
            // انعكاس الصلاحيات الفوري مضمون عند التعديل من شاشة الأدمن عبر RefreshUserSecurityStamp
            // (UpdateSecurityStampAsync + RefreshSignInAsync) في AdminController.

            //services.AddScoped<IClaimsTransformation, WindowsUserClaimHandler>();

            // إعدادات ملفات تعريف الارتباط للهوية
            services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = ".AspNetCore.Identity.Application";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;
                options.LoginPath = "/Account/Login"; // مسار تسجيل الدخول
                options.AccessDeniedPath = "/Account/AccessDenied"; // مسار رفض الوصول
            });

            // ===== إعدادات Identity الجديدة للتسجيل التلقائي =====
            services.Configure<IdentityOptions>(opts =>
            {
                opts.ClaimsIdentity.RoleClaimType = ClaimTypes.Role;
                // إعدادات كلمة المرور (مبسطة لأننا لا نستخدمها)
                opts.Password.RequireDigit = false;
                opts.Password.RequiredLength = 1;
                opts.Password.RequireNonAlphanumeric = false;
                opts.Password.RequireUppercase = false;
                opts.Password.RequireLowercase = false;
                opts.Password.RequiredUniqueChars = 0;
                // إعدادات اسم المستخدم
                opts.User.RequireUniqueEmail = false;
                opts.User.AllowedUserNameCharacters = null; // السماح بجميع الأحرف في أسماء المستخدمين

                // إعدادات القفل
                opts.Lockout.AllowedForNewUsers = false; // تعطيل القفل للمستخدمين الجدد
                opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(100);
                opts.Lockout.MaxFailedAccessAttempts = 100; // زيادة عدد المحاولات المسموحة
            });
            // ===== نهاية إعدادات Identity الجديدة =====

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

            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30); // مدة الجلسة 10 دقائق
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            services.AddAuthentication().AddGoogle(opts =>
            {
                opts.ClientId = "717469225962-3vk00r8tglnbts1cgc4j1afqb358o8nj.apps.googleusercontent.com";
                opts.ClientSecret = "babQzWPLGwfOQVi0EYR-7Fbb";
                opts.SignInScheme = IdentityConstants.ExternalScheme;
            });

            //services.AddAuthentication(options =>
            //{
            //    options.DefaultScheme = NegotiateDefaults.AuthenticationScheme;
            //    options.DefaultChallengeScheme = NegotiateDefaults.AuthenticationScheme;
            //}).AddNegotiate();

            /*services.Configure<IdentityOptions>(opts =>
            {
                opts.SignIn.RequireConfirmedEmail = true;
            });*/

            services.AddRazorPages();
            services.AddControllersWithViews();

            JsonSerializerSettings settings = new JsonSerializerSettings { TypeNameHandling = Newtonsoft.Json.TypeNameHandling.None };

            services.AddControllers().AddJsonOptions(jsonOptions =>
            {
                jsonOptions.JsonSerializerOptions.PropertyNamingPolicy = null;
            });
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
            // app.UseHttpsRedirection();
            
            // تصحيح الرابط الخاطئ Accunt -> Account
            var options = new RewriteOptions()
                .AddRewrite("^Accunt/(.*)", "Account/$1", skipRemainingRules: true);
            app.UseRewriter(options);

            app.UseStaticFiles();
            app.UseSession();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            //app.UseUserRoleMiddleware();

            app.UseEndpoints(endpoints =>
            {
                // السماح بالوصول للصفحات العامة بدون authorization
                endpoints.MapControllerRoute(
                    name: "account_login",
                    pattern: "Account/Login",
                    defaults: new { controller = "Account", action = "Login" });

                endpoints.MapControllerRoute(
                    name: "account_access_denied",
                    pattern: "Account/AccessDenied",
                    defaults: new { controller = "Account", action = "AccessDenied" });

                // الباقي يتطلب authorization
                endpoints.MapRazorPages().RequireAuthorization();

                // الـ Route الافتراضي
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}")
                    .RequireAuthorization();

                endpoints.MapControllerRoute(
                    name: "For_storecheckItemsReceived",
                    pattern: "{controller=StoreCheckItemsReceivedDtls}/{action=Create}/{seq?}/{Captureno?}/{result?}/{qty?}")
                    .RequireAuthorization();

                endpoints.MapControllerRoute(
                    name: "CompanyAgreementSales",
                    pattern: "{controller=CompanyAgreementSales}/{action=Index}/{agrmntNo?}")
                    .RequireAuthorization();

                endpoints.MapControllerRoute(
                    name: "ForReports",
                    pattern: "{controller=Reports}/{action=Spend_Income_EL_Orders_Markets_RPT}/{no?}/{Checked_Markets?}")
                    .RequireAuthorization();
            });
        }
    }
}
