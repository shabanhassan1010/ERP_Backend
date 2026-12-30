namespace ErpSystem.Application.Features.Me.DTOs;

// What the screen needs to draw the menu and the name at the top.
public class MyAccessResponse
{
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;   // the employee's name, or the user name when there is no employee
    public List<string> Roles { get; set; } = [];
    public List<string> Pages { get; set; } = [];             // see PageKeys
    public string HomePage { get; set; } = string.Empty;     // one of Pages: open it after sign-in
}
