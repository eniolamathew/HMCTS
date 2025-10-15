using FluentValidation;
using Task.Models.Domain;

namespace Task.Models.Validation
{
    public class TaskUpdateDomainValidator : AbstractValidator<TaskUpdateDomainEntity>
    {
        public TaskUpdateDomainValidator()
        {
            // ID must be valid
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Task.Id.MustBeGreaterThanZero");

            // Title validation
            RuleFor(x => x.Title)
                .NotNull().WithMessage("Task.Title.CannotBeNull")
                .NotEmpty().WithMessage("Task.Title.CannotBeEmpty");

            // Description validation
            RuleFor(x => x.Description)
                .MaximumLength(2000).WithMessage("Task.Description.CannotExceedMaxLengthOf2000")
                .NotNull().WithMessage("Task.Description.CannotBeNull")
                .NotEmpty().WithMessage("Task.Description.CannotBeEmpty")
                .MustNotContainHtml().WithMessage("Task.Description.MustNotContainHtml");

            // CaseNumber validation
            RuleFor(x => x.CaseNumber)
                .NotNull().WithMessage("Task.CaseNumber.CannotBeNull")
                .NotEmpty().WithMessage("Task.CaseNumber.CannotBeEmpty")
                .MustNotContainHtml().WithMessage("Task.CaseNumber.MustNotContainHtml");

            // Status validation (assuming enum/int mapping like before)
            RuleFor(x => x.Status)
                .NotNull().WithMessage("Task.CaseNumber.CannotBeNull")
                .NotEmpty().WithMessage("Task.CaseNumber.CannotBeEmpty");
        }
    }
}
