using ExamSynopsis.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<WikiDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Wiki"))
    .UseSnakeCaseNamingConvention());

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();
