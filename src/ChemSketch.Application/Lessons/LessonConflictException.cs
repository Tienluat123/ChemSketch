namespace ChemSketch.Application.Lessons;

public sealed class LessonConflictException : Exception
{
    public LessonConflictException() : base("Bài giảng đã được sửa ở nơi khác. Hãy tải lại trước khi cập nhật hoặc xóa.") { }
}
