using System.Reflection;
using System.Text.Json.Nodes;
using EmployeeService.Api.Common;
using EmployeeService.Api.ErrorHandling;
using EmployeeService.Application;
using EmployeeService.Application.Common;
using EmployeeService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

var timeReportingSettings = builder.Configuration
    .GetSection(TimeReportingSettings.SectionName)
    .Get<TimeReportingSettings>() ?? new TimeReportingSettings();
if (timeReportingSettings.MaxHoursPerDay is < 1 or > 24)
    throw new InvalidOperationException($"TimeReportingSettings:MaxHoursPerDay must be between 1 and 24. Current value: {timeReportingSettings.MaxHoursPerDay}");
builder.Services.AddSingleton(timeReportingSettings);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Missing fields are rejected instead of silently becoming default values.
    options.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
    options.JsonSerializerOptions.RespectNullableAnnotations = true;

    options.JsonSerializerOptions.Converters.Add(new TimeOnlyJsonConverter());
});
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemCodes.ApplyConventions);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi(options =>
{
    // Without an example, Swagger UI fills a time field with the current time, seconds and milliseconds included.
    options.AddSchemaTransformer((schema, context, _) =>
    {
        if (context.JsonTypeInfo.Type == typeof(TimeOnly))
        {
            schema.Examples = [JsonValue.Create("09:00")!];
        }

        return Task.CompletedTask;
    });
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<LinkFactory>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// The build starts the application to generate openapi.json; it must not touch the database.
var isGeneratingOpenApiDocument = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
if (!isGeneratingOpenApiDocument)
{
    await app.Services.MigrateDatabaseAsync();
}

// Fix the request's time before anything else runs.
app.Use((context, next) =>
{
    context.RequestServices.GetRequiredService<RequestClock>();
    return next(context);
});

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Employee Service v1"));

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
