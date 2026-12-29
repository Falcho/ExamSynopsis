using ExamSynopsis.Data;
using ExamSynopsis.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<WikiDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Wiki"))
    .UseSnakeCaseNamingConvention());

builder.Services.AddControllers();

builder.Services.AddScoped<IPageHistoryService, AuditedPageService>();
builder.Services.AddScoped<IPageHistoryService, VersionedPageService>();

var app = builder.Build();

app.MapControllers();

app.Run();
