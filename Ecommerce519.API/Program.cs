using ECommerce.Configurations;
using Ecommerce519.API.Services;
using Ecommerce519.API.Utitlies.DBInitilizer;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using QuestPDF.Infrastructure;
using Scalar.AspNetCore;
using Stripe;
using System.Globalization;
using System.Security.Claims;
using System.Text;
var builder = WebApplication.CreateBuilder(args);


// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
var connectionString =
  builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string"
      + "'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(option =>
{

    option.UseSqlServer(connectionString);
});
builder.Services.AddSignalR();
builder.Services.AddScoped<IProductService, Ecommerce519.API.Services.ProductService>();
builder.Services.AddScoped<ICartService, Ecommerce519.API.Services.CartService>();
builder.Services.AddScoped<IRepository<Brand>, Repository<Brand>>();
builder.Services.AddScoped<IRepository<Category>, Repository<Category>>();
builder.Services.AddScoped<IRepository<Ecommerce519.API.Models.product>, Repository<Ecommerce519.API.Models.product>>();
builder.Services.AddScoped<IRepository<ProductSubImg>, Repository<ProductSubImg>>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductColorRepository, ProductColorRepository>();
builder.Services.AddScoped<IRepository<ApplicationUserOTP>, Repository<ApplicationUserOTP>>();
builder.Services.AddScoped<IRepository<Cart>, Repository<Cart>>();
builder.Services.AddScoped<IRepository<Promotion>, Repository<Promotion>>();
builder.Services.AddScoped<IRepository<Order>, Repository<Order>>();
builder.Services.AddScoped<IOrderItemRepository, OrderItemRepository>();
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(option =>
{
    option.User.RequireUniqueEmail = true;
    option.Password.RequiredLength = 8;
    option.Password.RequireNonAlphanumeric = false;
    option.SignIn.RequireConfirmedEmail = true;
})
   .AddEntityFrameworkStores<ApplicationDbContext>()
   .AddDefaultTokenProviders();

builder.Services.AddTransient<ITokenService, Ecommerce519.API.Services.TokenService>();

// Add localization
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
const string defaultCulture = "en";

var supportedCultures = new[]
{
            new CultureInfo(defaultCulture),
            new CultureInfo("ar"),
            new CultureInfo("fr"),
};

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(defaultCulture);
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});


// Configure the application cookie settings

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login"; // Default login path
    options.AccessDeniedPath = "/Identity/Account/AccessDenied"; // Default access denied path
});

builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddScoped<IDBInitializer, DBInitializer>();
builder.Services.RegisterMapsterConfig();

builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection("Stripe"));

//configuration jwt token
StripeConfiguration.ApiKey = builder.Configuration["Stripe:SecretKey"];
builder.Services.AddAuthentication(option =>
{
    option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
}).
AddJwtBearer(config =>
{
    config.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateAudience = true,
        ValidateIssuer = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = "https://localhost:7263",
        ValidAudience = "https://localhost:7263",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("4BB86D85AE74ABD1D96DB199A2D894BB86D85AE74ABD1D96DB199A2D89"))
    };
    // هنا بنضيف الـ TokenVersion في الـ Claims بتاعة التوكن
    config.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();

            // هات الـ userId و الـ TokenVersion من الـ Claims بتاعة التوكن اللي مبعوت
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var tokenVersionClaim = context.Principal?.FindFirst("TokenVersion")?.Value;

            if (userId == null || tokenVersionClaim == null)
            {
                context.Fail("Unauthorized");
                return;
            }

            var user = await userManager.FindByIdAsync(userId);

            // لو اليوزر مش موجود أو الـ TokenVersion اتغيرت عن اللي في التوكن (يعني حصل Revoke)
            if (user == null || user.TokenVersion.ToString() != tokenVersionClaim)
            {
                context.Fail("Token has been revoked or invalidated.");
            }
        }
    };
});
builder.Services.AddAuthentication(option =>
{
    option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
});

//add who can access on cors
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
                 //if specify special domains
                //.WithOrigins()
                .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .SetIsOriginAllowed(origin => true); // للسماح لأي مصدر بالاتصال أثناء التطوير
    });
});
// licinse for questpdf(generate reports
QuestPDF.Settings.UseSystemFonts = true; // تفعيل استخدام خطوط النظام (زي Arial وغيرها))
QuestPDF.Settings.License = LicenseType.Community; // لو للاستخدام المجاني / التعليمي
var app = builder.Build();
var scope = app.Services.CreateScope();
var service = scope.ServiceProvider.GetService<IDBInitializer>();
app.UseStaticFiles();
service!.Initialize();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); 
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);
app.UseCors("AllowAll");
app.MapHub<ChatHub>("/chatHub");
app.MapControllers();

app.Run();
