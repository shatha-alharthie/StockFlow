using StockFlow.API.Extensions;
using StockFlow.API.Middleware;
using StockFlow.API.Security;

if (PasswordHashCommand.TryRun(args)) return;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddStockFlowDependencies(builder.Configuration);
builder.Services.AddStockFlowAuthentication(builder.Configuration);
builder.Services.AddStockFlowRateLimiting();
builder.Services.AddStockFlowSwagger();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "alive" })).AllowAnonymous();
app.Run();
