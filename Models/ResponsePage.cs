namespace CRbooru.Models;

public record ResponsePage<T>(IReadOnlyList<T> Items, PaginationInfo PaginationInfo);