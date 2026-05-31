using System.ComponentModel.DataAnnotations;
using Ganss.Xss;

namespace SafeVault.Filters;

public class SecurityValidationFilter<T> : IEndpointFilter where T : class
{
    private readonly HtmlSanitizer _sanitizer = new();

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var argument = context.Arguments.FirstOrDefault(a => a is T) as T;

        if (argument == null) return Results.BadRequest("Invalid model");

        var validationContext = new ValidationContext(argument);
        var validationResults = new List<ValidationResult>();

        if (!Validator.TryValidateObject(argument, validationContext, validationResults, true))
        {
            return Results.ValidationProblem(validationResults.ToDictionary(r => r.MemberNames.First(), r => new[] { r.ErrorMessage! }));
        }

        foreach (var prop in typeof(T).GetProperties().Where(p => p.PropertyType == typeof(string)))
        {
            var val = prop.GetValue(argument) as string;
            if (!string.IsNullOrEmpty(val))
            {
                prop.SetValue(argument, _sanitizer.Sanitize(val));
            }
        }

        return await next(context);
    }
}
