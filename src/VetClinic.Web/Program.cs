using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.WebEncoders;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Data.Entities;
using VetClinic.Data.Seeding;
using VetClinic.Services;

namespace VetClinic.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found. Run: " +
                    "dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<value>\" --project src/VetClinic.Web");
            }

            builder.Services.AddDbContext<VetClinicDbContext>(options =>
                options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly("VetClinic.Data")));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services
                .AddDefaultIdentity<ApplicationUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false;
                    options.User.RequireUniqueEmail = true;
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<VetClinicDbContext>();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                options.AccessDeniedPath = "/Home/StatusCode/403";
            });

            // Render Bulgarian (Cyrillic) text as-is instead of HTML entities.
            builder.Services.Configure<WebEncoderOptions>(options =>
                options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic));

            builder.Services.AddVetClinicServices();

            builder.Services.AddControllersWithViews(options =>
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
            builder.Services.AddRazorPages();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<VetClinicDbContext>().Database.MigrateAsync();
                await DatabaseSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // 404, 403 and other empty error responses get a Bulgarian page.
            app.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}");

            // Numbers and dates from forms are always read the same way (12.5, 2026-12-15),
            // whatever the regional settings of the server are. The views format values for Bulgarian readers.
            var formCulture = new RequestCulture(CultureInfo.InvariantCulture);
            app.UseRequestLocalization(new RequestLocalizationOptions
            {
                DefaultRequestCulture = formCulture,
                SupportedCultures = [CultureInfo.InvariantCulture],
                SupportedUICultures = [CultureInfo.InvariantCulture],
            });

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapRazorPages()
                .WithStaticAssets();

            await app.RunAsync();
        }
    }
}
