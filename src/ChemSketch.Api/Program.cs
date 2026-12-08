using ChemSketch.Api;
using ChemSketch.Application.Lessons;
using ChemSketch.Application.Persistence;
using ChemSketch.Infrastructure.Lessons;
using ChemSketch.Infrastructure.Persistence;

if (args.Contains("--version") || args.Contains("--check-installation"))
{
    Console.WriteLine(typeof(LessonEndpoints).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
        .Cast<System.Reflection.AssemblyInformationalVersionAttribute>().Single().InformationalVersion);
    return;
}

var builder = WebApplication.CreateBuilder(args);
// Mặc định chỉ phục vụ máy này. Thư viện chưa có tài khoản/phân quyền để đưa lên Internet.
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://127.0.0.1:5088");
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 4_000_000);
var directory = builder.Configuration["Library:Directory"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChemSketch", "Lessons");
builder.Services.AddSingleton<IDocumentSerializer, JsonDocumentSerializer>();
builder.Services.AddSingleton<ILessonRepository>(new FileLessonRepository(directory));
builder.Services.AddSingleton<ILessonLibrary, LessonLibraryService>();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
LessonEndpoints.Map(app);
app.Run();
