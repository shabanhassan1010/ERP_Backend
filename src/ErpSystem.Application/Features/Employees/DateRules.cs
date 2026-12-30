using FluentValidation;

namespace ErpSystem.Application.Features.Employees;

public static class DateRules
{
    // The change happens when HR saves, so a date in the future would say something that is not true yet.
    // Local time of the server, not UTC: after midnight in Cairo the day in UTC is still yesterday. So the server keeps the time zone of Egypt.
    public static void MustBeTodayOrBefore<T>(this IRuleBuilderInitial<T, DateOnly?> rule, TimeProvider timeProvider, string whenEmpty)
    {
        rule
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage(whenEmpty)
            .Must(date => date <= DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime)).WithMessage("The date can't be in the future.");
    }
}
