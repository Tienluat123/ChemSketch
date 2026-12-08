using System.Text;
using ChemSketch.Application.Lessons;

namespace ChemSketch.Api;

internal static class LessonEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/lessons");
        group.AddEndpointFilter(async (context, next) =>
        {
            try { return await next(context); }
            catch (LessonConflictException error) { return Results.Problem(error.Message, statusCode: 409); }
            catch (ArgumentException error) { return Results.Problem(error.Message, statusCode: 400); }
            catch (InvalidDataException error) { return Results.Problem(error.Message, statusCode: 400); }
        });
        group.MapGet("/", async (ILessonLibrary library, CancellationToken token, string? query = null,
            int page = 1, int pageSize = 12) => Results.Ok(await library.SearchAsync(query ?? "", page, pageSize, token)));
        group.MapGet("/{id:guid}", async (Guid id, ILessonLibrary library, CancellationToken token) =>
        {
            var lesson = await library.GetAsync(id, token);
            return lesson is null ? Results.NotFound() : Results.Ok(lesson);
        });
        group.MapGet("/{id:guid}/document", async (Guid id, ILessonLibrary library, CancellationToken token) =>
        {
            var lesson = await library.GetAsync(id, token);
            return lesson is null ? Results.NotFound() : Results.File(Encoding.UTF8.GetBytes(lesson.DocumentJson),
                "application/json", $"ChemSketch-{id:N}.json");
        });
        group.MapPost("/", async (LessonDraft draft, ILessonLibrary library, CancellationToken token) =>
        {
            var lesson = await library.CreateAsync(draft, token);
            return Results.Created($"/api/lessons/{lesson.Summary.Id}", lesson);
        });
        group.MapPut("/{id:guid}", async (Guid id, LessonDraft draft, ILessonLibrary library, CancellationToken token) =>
        {
            var lesson = await library.UpdateAsync(id, draft, token);
            return lesson is null ? Results.NotFound() : Results.Ok(lesson);
        });
        group.MapDelete("/{id:guid}", async (Guid id, long expectedVersion, ILessonLibrary library, CancellationToken token) =>
            await library.DeleteAsync(id, expectedVersion, token) ? Results.NoContent() : Results.NotFound());
    }
}
