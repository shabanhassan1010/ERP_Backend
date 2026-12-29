using FluentValidation;

namespace ErpSystem.Application.Features.JobTitles.Commands;

public class JobTitleFieldsValidator : AbstractValidator<JobTitleFields>
{
    public JobTitleFieldsValidator()
    {
        // The lengths are those of the columns.
        RuleFor(x => x.NameEn)
            .NotEmpty().WithMessage("Enter the English name.")
            .MaximumLength(100);
        RuleFor(x => x.NameAr).MaximumLength(100);

        // A missing position arrives as 0, which is not one of the four.
        RuleFor(x => x.PositionLevel)
            .IsInEnum().WithMessage("Choose the position: Owner, Manager, Supervisor or Employee.");
    }
}

public class CreateJobTitleCommandValidator : AbstractValidator<CreateJobTitleCommand>
{
    public CreateJobTitleCommandValidator() => Include(new JobTitleFieldsValidator());
}

public class UpdateJobTitleCommandValidator : AbstractValidator<UpdateJobTitleCommand>
{
    public UpdateJobTitleCommandValidator() => Include(new JobTitleFieldsValidator());
}
