using AutoMapper;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;

namespace ReceivingSystem.Bll.Services;

public class AccessAuditService : IAccessAuditService
{
    private readonly IAccessDeniedLogDal _dal;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;

    public AccessAuditService(IAccessDeniedLogDal dal, IMapper mapper, TimeProvider? timeProvider = null)
    {
        _dal = dal;
        _mapper = mapper;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public void RecordAccessDenied(AccessDeniedEntryDto entry)
    {
        // Час фіксує сервер, а не той, хто викликає
        entry.OccurredAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        _dal.Add(_mapper.Map<AccessDeniedEntry>(entry));
    }

    public IReadOnlyList<AccessDeniedEntryDto> GetLatest(int count = 100) =>
        _mapper.Map<List<AccessDeniedEntryDto>>(_dal.GetLatest(Math.Clamp(count, 1, 1000)));
}
