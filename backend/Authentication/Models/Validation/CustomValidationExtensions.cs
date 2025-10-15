using FluentValidation;
using System.Text.RegularExpressions;

namespace Task.Models.Validation
{
    public static class CustomValidationExtensions
    {
        public static IRuleBuilderOptions<T, string> MustNotContainHtml<T>(
            this IRuleBuilder<T, string> ruleBuilder)
        {
            return ruleBuilder.Must(value =>
                string.IsNullOrEmpty(value) || !Regex.IsMatch(value, "<.*?>"));
        }
    }
}
