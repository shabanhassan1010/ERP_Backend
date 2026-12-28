namespace ErpSystem.Application.Common.Models;

// The shape of every refused answer. Same names as ApiResponse, so the screen reads "success" and "message" in both.
public class ErrorResponse
{
    public bool Success { get; set; }   // always false
    public string Message { get; set; } = string.Empty;

    // Only when the screen must do something special, such as open another page. See ErrorCodes.
    public string? Code { get; set; }

    // Only for 400: the name of the field, then what is wrong with it.
    public Dictionary<string, string[]>? Errors { get; set; }
}
