using System.Reflection;
using EmployeeService.Api.ErrorHandling;
using EmployeeService.Application;
using EmployeeService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // A request body must contain every field of its record, and null only where the record allows it.
    // Without these, a missing date or number would silently become its default value.
    options.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
    options.JsonSerializerOptions.RespectNullableAnnotations = true;
});
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemCodes.ApplyConventions);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// The build starts this application to generate the OpenAPI document (see the project file).
// The database must not be created or migrated as a side effect of a build.
var isGeneratingOpenApiDocument = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
if (!isGeneratingOpenApiDocument)
{
    await app.Services.MigrateDatabaseAsync();
}

// Every error leaves the service as a Problem Details response.
app.UseExceptionHandler();
app.UseStatusCodePages();

// The OpenAPI document and Swagger UI are available in every environment,
// so the API can be explored however the service is started.
app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Employee Service v1"));

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
