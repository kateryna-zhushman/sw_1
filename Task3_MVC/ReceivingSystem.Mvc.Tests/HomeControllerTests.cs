using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using ReceivingSystem.Mvc.Controllers;
using ReceivingSystem.Mvc.Models;

namespace ReceivingSystem.Mvc.Tests;

[TestFixture]
public class HomeControllerTests
{
    [Test]
    public void StatusCode_404_ReturnsNotFoundModel()
    {
        using var controller = new HomeController(NullLogger<HomeController>.Instance);
        TestHelpers.Attach(controller);

        var model = (StatusCodeViewModel)((ViewResult)controller.StatusCode(404)).Model!;

        Assert.That(model.IsNotFound, Is.True);
    }

    [Test]
    public void Index_ReturnsView()
    {
        using var controller = new HomeController(NullLogger<HomeController>.Instance);

        Assert.That(controller.Index(), Is.InstanceOf<ViewResult>());
    }
}
