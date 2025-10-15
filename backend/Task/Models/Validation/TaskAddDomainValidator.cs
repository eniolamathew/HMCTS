using FluentValidation;
using Task.Interfaces;
using Task.Models.Domain;
using Task.Models.Validation;

namespace Task.Models.Validators
{
    public class TaskAddDomainValidator : AbstractValidator<TaskAddDomainEntity>
    {
        public TaskAddDomainValidator(ITaskDomain taskDomain)
        {
            // Payload related rules
            RuleFor(x => x.CaseNumber)
                .NotNull().WithMessage("Task.CaseNumber.CannotBeNull")
                .NotEmpty().WithMessage("Task.CaseNumber.CannotBeEmpty")
                .MustNotContainHtml().WithMessage("Task.CaseNumber.MustNotContainHtml");

            RuleFor(x => x.Description)
                .MaximumLength(2000).WithMessage("Task.Description.CannotExceedMaxLengthOf2000")
                .NotNull().WithMessage("Task.Description.CannotBeNull")
                .NotEmpty().WithMessage("Task.Description.CannotBeEmpty")
                .MustNotContainHtml().WithMessage("Task.Description.MustNotContainHtml");

            RuleFor(x => x.Title)
                .NotNull().WithMessage("Task.Title.CannotBeNull")
                .NotEmpty().WithMessage("Task.Title.CannotBeEmpty");

            RuleFor(x => x.Status)
                .NotNull().WithMessage("Task.Status.CannotBeNull")
                .NotEmpty().WithMessage("Task.Status.CannotBeEmpty");
        }
    }
}
