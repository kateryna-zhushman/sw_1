using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using ReceivingSystem.Mvc.Mapping;

namespace ReceivingSystem.Mvc.Tests;

[TestFixture]
public class MappingTests
{
    [Test]
    public void DtoToViewModelProfile_IsValid()
    {
        // Кожна властивість моделі представлення має джерело або явне правило
        new MapperConfiguration(cfg => cfg.AddProfile<DtoToViewModelProfile>(), NullLoggerFactory.Instance)
            .AssertConfigurationIsValid();
    }
}
