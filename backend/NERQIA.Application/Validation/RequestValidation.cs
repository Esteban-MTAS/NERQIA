using System.ComponentModel.DataAnnotations;

namespace NERQIA.Application.Validation;

public static class RequestValidation
{
    public static IReadOnlyDictionary<string, string[]> Validate(object request)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(request);

        Validator.TryValidateObject(request, context, results, validateAllProperties: true);

        return results
            .SelectMany(result =>
                result.MemberNames.DefaultIfEmpty(string.Empty)
                    .Select(member => new
                    {
                        Member = ToCamelCase(member),
                        Message = result.ErrorMessage ?? "El valor no es válido."
                    }))
            .GroupBy(item => item.Member)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.Message).Distinct().ToArray());
    }

    private static string ToCamelCase(string value) =>
        string.IsNullOrEmpty(value)
            ? value
            : char.ToLowerInvariant(value[0]) + value[1..];
}
