using EmployeeService.Application;
using EmployeeService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

await app.Services.MigrateDatabaseAsync();

// The OpenAPI document and Swagger UI are available in every environment,
// so the API can be explored however the service is started.
app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Employee Service v1"));

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
