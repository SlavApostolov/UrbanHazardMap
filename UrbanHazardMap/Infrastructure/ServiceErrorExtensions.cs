using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace UrbanHazardMap.Infrastructure
{
    public static class ServiceErrorExtensions
    {
        // Shows an ArgumentException from a service as a form error.
        // The exception's ParamName ("name", "institutionId") becomes the field ("Name", "InstitutionId");
        // without a ParamName the error goes to the validation summary.
        public static void AddServiceError(this ModelStateDictionary modelState, ArgumentException exception)
        {
            var key = string.IsNullOrEmpty(exception.ParamName)
                ? string.Empty
                : char.ToUpperInvariant(exception.ParamName[0]) + exception.ParamName[1..];

            // ArgumentException.Message ends with " (Parameter 'x')"; users should not see that.
            var message = exception.Message;
            var suffixStart = message.IndexOf(" (Parameter '", StringComparison.Ordinal);

            modelState.AddModelError(key, suffixStart >= 0 ? message[..suffixStart] : message);
        }
    }
}
