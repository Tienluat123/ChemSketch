namespace ChemSketch.Application.Lessons;

public sealed record LessonPage(IReadOnlyList<LessonSummary> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
}
