namespace ErpSystem.Application.Common.Models;

// Words that the screen checks. The message can be changed or translated at any time; these can't.
public static class ErrorCodes
{
    public const string PasswordChangeRequired = "PASSWORD_CHANGE_REQUIRED";

    // 409: the row is not the one that the person opened. The screen offers to load it again.
    public const string ChangedBySomebodyElse = "CHANGED_BY_SOMEBODY_ELSE";
}
