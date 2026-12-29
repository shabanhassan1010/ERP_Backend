namespace ErpSystem.Application.Common.Models;

// One page of a list, and how many rows there are in all, so the screen can draw the page numbers.
public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
