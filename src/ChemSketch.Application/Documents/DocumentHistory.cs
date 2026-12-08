namespace ChemSketch.Application.Documents;

// Giữ các snapshot gần nhất; bỏ bước cũ nhất khi đạt giới hạn.
internal sealed class DocumentHistory
{
    private readonly LinkedList<DocumentState> states = new();
    private readonly int capacity;

    public DocumentHistory(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        this.capacity = capacity;
    }

    public int Count => states.Count;

    public void Push(DocumentState state)
    {
        states.AddLast(state);
        if (states.Count > capacity)
            states.RemoveFirst();
    }

    public bool TryPop(out DocumentState state)
    {
        if (states.Last is not { } last)
        {
            state = null!;
            return false;
        }

        state = last.Value;
        states.RemoveLast();
        return true;
    }

    public void Clear() => states.Clear();
}
