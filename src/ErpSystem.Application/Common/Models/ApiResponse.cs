namespace ErpSystem.Application.Common.Models;

// The shape of every successful answer: { "data": ..., "success": true, "message": "..." }
public class ApiResponse<T>
{
    public T? Data { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
