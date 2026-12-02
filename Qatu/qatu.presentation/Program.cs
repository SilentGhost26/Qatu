using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.OData;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.IdentityModel.Tokens;
using qatu.application.mapper;
using qatu.application.service;
using qatu.application.service.impl;
using Qatu.Domain.Enums;
using qatu.infrastructure;
using Qatu.OpenApi;
using Qatu.Querying;
using Scalar.AspNetCore;
using Qatu.Infrastructure.Configuration;
using Qatu.Infrastructure.Persistence;

EnvironmentConfiguration.Load();
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

var projectId = builder.Configuration["Firebase:ProjectId"]
                ?? throw new InvalidOperationException("Firebase:ProjectId is missing");

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = $"https://securetoken.google.com/{projectId}";
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = $"https://securetoken.google.com/{projectId}",
            ValidateAudience = true,
            ValidAudience = projectId,
            ValidateLifetime = true,
            RoleClaimType = "role"
        };
    });

builder.Services.Configure<JsonOptions>(
    options =>
    {
        options.SerializerOptions.Converters.Add(
            new JsonStringEnumConverter<SellerType>(
                JsonNamingPolicy.CamelCase,
                allowIntegerValues: false)); 
        options.SerializerOptions.Converters.Add(
            new JsonStringEnumConverter<RequestStatus>(
                JsonNamingPolicy.CamelCase,
                allowIntegerValues: false)); 
        options.SerializerOptions.Converters.Add(
            new JsonStringEnumConverter<UserRole>(
                JsonNamingPolicy.CamelCase,
                allowIntegerValues: false)); 
        options.SerializerOptions.Converters.Add(
            new JsonStringEnumConverter<ProductCategory>(
                JsonNamingPolicy.CamelCase,
                allowIntegerValues: false)); 
        options.SerializerOptions.Converters.Add(
            new JsonStringEnumConverter<OrderStatus>(
                JsonNamingPolicy.CamelCase,
                allowIntegerValues: false)); 
    });

builder.Services.AddControllers()
    .AddApplicationPart(typeof(MetadataController).Assembly)
    .AddOData(CatalogODataConfiguration.Configure)
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(
                JsonNamingPolicy.CamelCase,
                allowIntegerValues: false));
    });

builder.Services.AddScoped<UserMapper>();
builder.Services.AddScoped<RequestMapper>();
builder.Services.AddScoped<CartMapper>();
builder.Services.AddScoped<OrderMapper>();
builder.Services.AddScoped<SalespersonMapper>();
builder.Services.AddScoped<ProductMapper>();
builder.Services.AddScoped<ImageMapper>();
builder.Services.AddScoped<IProductService, ProductServiceImpl>();
builder.Services.AddScoped<IUserService, UserServiceImpl>();
builder.Services.AddScoped<IRequestService, RequestServiceImpl>();
builder.Services.AddScoped<ICartService, CartServiceImpl>();
builder.Services.AddScoped<IOrderService, OrderServiceImpl>();
builder.Services.AddScoped<ISalespersonService, SalespersonServiceImpl>();


var frontendOrigin = builder.Configuration["Frontend:Origin"]
                     ?? throw new InvalidOperationException("Frontend:Origin is missing");

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend",
        bd =>
        {
            bd.WithOrigins(frontendOrigin)
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<QatuDbContext>();
    await dbContext.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Authentication = new ScalarAuthenticationOptions
        {
            PreferredSecurityScheme = "Bearer"
        };
    });
}

// A deployment can disable this when a reverse proxy handles public HTTPS.
if (app.Configuration.GetValue("HttpsRedirection:Enabled", true))
{
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
