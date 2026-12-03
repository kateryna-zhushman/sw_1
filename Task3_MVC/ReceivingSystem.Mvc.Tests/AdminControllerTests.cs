using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Controllers;
using ReceivingSystem.Mvc.Models;
using ReceivingSystem.Mvc.Security;

namespace ReceivingSystem.Mvc.Tests;

[TestFixture]
public class AdminControllerTests
{
    [Test]
    public void AccessLog_ReturnsMappedEntries()
    {
        var audit = new Mock<IAccessAuditService>();
        audit.Setup(a => a.GetLatest(AdminController.PageSize)).Returns(
        [
            new AccessDeniedEntryDto { Username = "viewer", Roles = "Viewer", Method = "GET", Path = "/Receipts/Create" },
            new AccessDeniedEntryDto { Username = "ghost", Roles = "", Method = "POST", Path = "/Receipts/Delete/1" }
        ]);
        using var controller = new AdminController(audit.Object, TestHelpers.CreateMapper());

        var model = (List<AccessLogEntryViewModel>)((ViewResult)controller.AccessLog()).Model!;

        Assert.That(model, Has.Count.EqualTo(2));
        Assert.That(model[0].Username, Is.EqualTo("viewer"));
        Assert.That(model[0].Path, Is.EqualTo("/Receipts/Create"));
        Assert.That(model[1].Roles, Is.EqualTo("—"), "Порожні ролі показуються як тире");
    }

    [Test]
    public void Controller_IsAdminOnly()
    {
        Assert.That(typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>()?.Roles, Is.EqualTo(AppRoles.Admin));
    }
}
