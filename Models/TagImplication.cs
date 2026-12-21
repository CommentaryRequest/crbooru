namespace CRbooru.Models;

public class TagImplication
{
    public int Id { get; init; }
    public required Tag Antecedent { get; init; }
    public int AntecedentId { get; init; }
    public required Tag Consequent { get; init; }
    public int ConsequentId { get; init; }
}
