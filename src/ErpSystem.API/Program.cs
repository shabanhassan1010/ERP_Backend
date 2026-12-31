using ErpSystem.API;
using ErpSystem.API.Helper;
using ErpSystem.API.Middleware;
using ErpSystem.Application;
using ErpSystem.Infrastructure;
using ErpSystem.Infrastructure.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationDependencies();
builder.Services.AddInfrastructureDependencies(builder.Configuration);

builder.Services.AddApiDependencies();   // controllers, the check of the access token, the limit of sign-in tries
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<SwaggerTokenTransformer>());
builder.Services.AddDatabaseHealthCheck();

var app = builder.Build();

// Before the first request: make sure that one SystemAdmin exists (LG-01).
// A scope is needed because the DbContext lives for one request, and there is no request yet.
using (var scope = app.Services.CreateScope())
{
    // ask the seeder to create a system admin if there is none
    var seeder = scope.ServiceProvider.GetRequiredService<FirstSystemAdminSeeder>();
    await seeder.SeedAsync();
}

// First, so it catches the errors of everything after it.
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages(EmptyErrorResponse.WriteAsync);   // an error with an empty body gets a message too

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();   // /openapi/v1.json: the list of endpoints, as JSON

    // /swagger: a page that draws that list, to try the endpoints by hand. Not on the server.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "ErpSystem API v1"));
}

app.UseHttpsRedirection();
app.UseRateLimiter();

// The order matters: who are you, then is your first password changed, then may you open this endpoint.
app.UseAuthentication();
app.UseMiddleware<PasswordChangeRequiredMiddleware>();
app.UseAuthorization();

app.MapControllers();  // map routes to the controllers , so the API can answer requests
app.MapHealthChecks("/health").AllowAnonymous();   // "Healthy" (200), or "Unhealthy" (503) when the database can't be reached

app.Run();
