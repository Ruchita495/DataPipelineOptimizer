// ============================================================
// Program.cs  — fixed for Swagger 404 issue
// ============================================================

using DataPipelineOptimizer.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Services ──────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Data Pipeline Optimizer API", Version = "v1" });
});

builder.Services.AddSingleton(builder.Configuration);
builder.Services.AddScoped<IDataEntryService, DataEntryService>();
builder.Services.AddSingleton<IAnomalyDetectionService, AnomalyDetectionService>();

builder.Services.AddCors(opt =>
    opt.AddPolicy("DevPolicy", p =>
        p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// ── FIX 1: Swagger always enabled (not just in Development) ──
// The if (IsDevelopment) guard silently skips Swagger when the
// ASPNETCORE_ENVIRONMENT variable is not set on your machine.
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Data Pipeline Optimizer v1");
    // FIX 2: serve Swagger UI at root '/' so both
    //   http://localhost:5000/
    //   http://localhost:5000/swagger/index.html  both work
    c.RoutePrefix = string.Empty;
});

app.UseCors("DevPolicy");

// FIX 3: removed UseHttpsRedirection() — it was silently
// redirecting http://localhost:5000 → https://localhost:5001
// and the browser showed ERR_CONNECTION_REFUSED or 404
// because the HTTPS dev cert wasn't trusted.
// Re-add this only when you deploy to production with a real cert.

app.UseAuthorization();
app.MapControllers();

app.Run();
