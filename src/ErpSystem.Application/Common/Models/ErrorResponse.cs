namespace ErpSystem.Application.Common.Models;

// The shape of every refused answer. Same names as ApiResponse, so the screen reads "success" and "message" in both.
public class ErrorResponse
{
    public bool Success { get; set; }   // always false
    public string Message { get; set; } = string.Empty;

    // Only for 400: the name of the field, then what is wrong with it.
    public Dictionary<string, string[]>? Errors { get; set; }
}
