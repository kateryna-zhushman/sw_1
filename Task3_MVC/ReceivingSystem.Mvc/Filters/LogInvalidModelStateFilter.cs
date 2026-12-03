using Microsoft.AspNetCore.Mvc.Filters;

namespace ReceivingSystem.Mvc.Filters;

/// <summary>
/// Фільтр дій: записує в журнал імена полів форми, що не пройшли перевірку (без значень — там може бути пароль).
/// </summary>
public class LogInvalidModelStateFilter(ILogger<LogInvalidModelStateFilter> logger) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ModelState.IsValid)
        {
            return;
        }

        var fields = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => entry.Key)
            .ToList();
        logger.LogInformation("Invalid input for {Action}: {Fields}", context.ActionDescriptor.DisplayName, fields);
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
