using ReceivingSystem.Bll.Dto;

namespace ReceivingSystem.Bll.Services;

/// <summary>
/// Журнал спроб доступу користувачів без потрібних привілегій.
/// </summary>
public interface IAccessAuditService
{
    void RecordAccessDenied(AccessDeniedEntryDto entry);
    IReadOnlyList<AccessDeniedEntryDto> GetLatest(int count = 100);
}
