namespace ReceivingSystem.Bll.Exceptions;

/// <summary>
/// Порушення бізнес-правила, яке користувач може виправити (контролер показує помилки у формі).
/// </summary>
public class BusinessRuleException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public BusinessRuleException(string error) : this(new[] { error }) { }

    public BusinessRuleException(IEnumerable<string> errors) : base(string.Join(" ", errors))
    {
        Errors = errors.ToList();
    }
}
