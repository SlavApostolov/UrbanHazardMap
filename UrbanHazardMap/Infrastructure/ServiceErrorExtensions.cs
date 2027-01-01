using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace UrbanHazardMap.Infrastructure
{
    public static class ServiceErrorExtensions
    {
        // Show service errors in the form
        // ParamName is the field name
        // else show in summary
        public static void AddServiceError(this ModelStateDictionary modelState, ArgumentException exception)
        {
            var key = string.IsNullOrEmpty(exception.ParamName)
                ? string.Empty
                : char.ToUpperInvariant(exception.ParamName[0]) + exception.ParamName[1..];

            // Remove the parameter name
            var message = exception.Message;
            var suffixStart = message.IndexOf(" (Parameter '", StringComparison.Ordinal);

            modelState.AddModelError(key, suffixStart >= 0 ? message[..suffixStart] : message);
        }
    }
}
