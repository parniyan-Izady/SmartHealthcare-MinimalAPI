using Scalar.AspNetCore;
using SmartHealthcare.Api.Endpoints;
using SmartHealthcare.Api.Extensions;
using SmartHealthcare.Api.Middlewares;
using SmartHealthcare.Application;
using SmartHealthcare.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Register Core Layers & Security
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddRolePolicies();

// API Documentation
builder.Services.AddOpenApi();

var app = builder.Build();

// HTTP Request Pipeline
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "SmartHealthcare OpenAPI Reference";
        options.Theme = ScalarTheme.Purple;
    });
}

app.UseAuthentication();
app.UseAuthorization();

// Route Endpoints
app.MapApiEndpoints();

app.Run();

