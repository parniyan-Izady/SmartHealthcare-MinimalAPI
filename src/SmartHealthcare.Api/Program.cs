using System.Text.Json.Serialization;
using FluentValidation;
using Scalar.AspNetCore;
using SmartHealthcare.Api.Endpoints;
using SmartHealthcare.Api.Extensions;
using SmartHealthcare.Api.Infrastructure;
using SmartHealthcare.Application;
using SmartHealthcare.Infrastructure;
using SmartHealthcare.Infrastructure.Persistence.DbContext;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddRolePolicies();
builder.Services.AddApiRateLimiting(builder.Configuration);
builder.Services.AddApiHealthChecks();

builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("DoctorsCatalog", policy =>
        policy.Expire(TimeSpan.FromMinutes(5))
              .Tag("doctors"));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("ApiCorsPolicy", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
        else if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<ApplicationDbSeeder>();
    await seeder.SeedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("SmartHealthcare API v1");
        options.WithTheme(ScalarTheme.Purple);
    });
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors("ApiCorsPolicy");
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapApiEndpoints();

app.Run();
