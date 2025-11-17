using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi; // use the root OpenApi namespace (works in your env)
using System.Text;
using UrbanApi.Data;
using UrbanApi.Services.Implementations;
using UrbanApi.Services.Interfaces;
using static UrbanApi.Services.Implementations.NotificationSenders;

var builder = WebApplication.CreateBuilder(args);

// ------------ JWT CONFIG ------------
//var jwtSection = builder.Configuration.GetSection("Jwt");
//var jwtKey = jwtSection.GetValue<string>("Key") ?? throw new InvalidOperationException("Jwt:Key not found");
//var jwtIssuer = jwtSection.GetValue<string>("Issuer");
//var jwtAudience = jwtSection.GetValue<string>("Audience");
//var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

// ------------ AUTHENTICATION ------------
//builder.Services.AddAuthentication(options =>
//{
//    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
//})
//.AddJwtBearer(options =>
//{
//    options.RequireHttpsMetadata = false; // dev
//    options.SaveToken = true;
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuerSigningKey = true,
//        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),

//        ValidateIssuer = true,
//        ValidIssuer = jwtIssuer,

//        ValidateAudience = true,
//        ValidAudience = jwtAudience,

//        ValidateLifetime = true,
//        ClockSkew = TimeSpan.FromSeconds(30)
//    };
//});


// ------------ AUTHORIZATION ------------
//builder.Services.AddAuthorization(options =>
//{
//    options.FallbackPolicy = new AuthorizationPolicyBuilder()
//        .RequireAuthenticatedUser()
//        .Build();
//});

// Register your service with DI
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IAvailabilityService, AvailabilityService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IProfessionalService, ProfessionalService>();
builder.Services.AddScoped<IServiceAdminService, ServiceAdminService>();
builder.Services.AddScoped<IServiceService, ServiceService>();
builder.Services.AddScoped<IProfessionalOnboardingService, ProfessionalOnboardingService>();
builder.Services.AddScoped<IProfessionalService, ProfessionalService>();
builder.Services.AddScoped<ICouponService, CouponService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();


// queue & background worker (queue is a singleton; worker is hosted)
builder.Services.AddSingleton<NotificationQueue>(sp => new NotificationQueue(capacity: 2000)); // keep concrete type for hosted service
builder.Services.AddSingleton<INotificationQueue>(sp => sp.GetRequiredService<NotificationQueue>());

// Register BackgroundService (hosted)
builder.Services.AddHostedService<NotificationBackgroundService>();

// Register all senders you want enabled — order matters (Email, Webhook, Push)
builder.Services.AddScoped<INotificationSender, EmailNotificationSender>();
builder.Services.AddScoped<INotificationSender, WebhookNotificationSender>();
builder.Services.AddScoped<INotificationSender, PushNotificationSender>();


builder.Services.AddScoped<INotificationService, NotificationService>();
// If NotificationService depends on NotificationQueue, it will resolve INotificationQueue above.


// ------------ DB CONTEXT ------------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ------------ AUTOMAPPER ------------
builder.Services.AddAutoMapper(typeof(UrbanApi.Mapping.MappingProfile));

// ------------ CONTROLLERS ------------
builder.Services.AddControllers();

// ------------ SWAGGER (root OpenApi types) ------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // basic doc using root OpenApi type (worked earlier for you)
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "UrbanClone API",
        Version = "v1",
        Description = "Backend API (development)"
    });

    // JWT definition (root OpenApi types)
    //c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    //{
    //    Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
    //    Name = "Authorization",
    //    In = ParameterLocation.Header,
    //    Type = SecuritySchemeType.Http,
    //    Scheme = "bearer",
    //    BearerFormat = "JWT"
    //});

    // OperationFilter registration (we'll use an operation filter to mark [Authorize] endpoints)
    //c.OperationFilter<UrbanApi.Filters.SwaggerAuthorizeOperationFilter>();
});

// ------------ CORS ------------
const string AllowLocalDev = "AllowLocalDev";
builder.Services.AddCors(options =>
{
    options.AddPolicy(AllowLocalDev, policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .WithOrigins("http://localhost:4200")
              .AllowCredentials();
    });
});

// ------------ BUILD APP ------------
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "UrbanClone API v1");
        c.RoutePrefix = "swagger";
    });
}
else
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

app.UseHttpsRedirection();

app.UseCors(AllowLocalDev);
//app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
