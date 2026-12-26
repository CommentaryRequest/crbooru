namespace CRbooru.Models;

public class Pool
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; } = "";
    public List<int> PostIds { get; set; } = [];
    public bool IsDeleted { get; set; } = false;

    public int? PreviousPostId(int current)
    {
        int currentIndex = PostIds.IndexOf(current);
        if (currentIndex == -1 || currentIndex == 0) {
            return null;
        }

        return PostIds[currentIndex - 1];
    }

    public int? NextPostId(int current)
    {
        int currentIndex = PostIds.IndexOf(current);
        if (currentIndex == -1 || currentIndex == PostIds.Count - 1) {
            return null;
        }

        return PostIds[currentIndex + 1];
    }

    public override string ToString() => $"Pool #{Id} '{Name}' (post ids: {string.Join(", ", PostIds)}, deleted: {IsDeleted})";
}
