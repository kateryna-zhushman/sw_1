using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Exceptions;
using ReceivingSystem.Bll.Services;
using ReceivingSystem.Mvc.Models;
using ReceivingSystem.Mvc.Security;

namespace ReceivingSystem.Mvc.Controllers;

/// <summary>
/// Робоче місце приймальника товару: журнал документів приймання, пошук, створення, редагування, видалення.
/// Переглядати можуть усі, хто увійшов; приймати й редагувати — Receiver і Admin; видаляти — лише Admin.
/// </summary>
[Authorize]
public class ReceiptsController(
    IReceiverService receiverService,
    IWebUserSession userSession,
    IMapper mapper,
    ILogger<ReceiptsController> logger,
    TimeProvider timeProvider) : Controller
{
    // GET /Receipts або /Receipts?search=молоко
    public IActionResult Index(string? search)
    {
        var receipts = receiverService.GetReceipts(search).ToList();
        logger.LogDebug("Receipts search {Search} returned {Count} items", search, receipts.Count);

        var model = new ReceiptIndexViewModel
        {
            Search = search,
            Receipts = mapper.Map<List<ReceiptDisplayViewModel>>(receipts)
        };
        return View(model);
    }

    // GET /Receipts/Details/5
    public IActionResult Details(int id)
    {
        var model = GetDisplayModel(id);
        return model == null ? NotFound() : View(model);
    }

    // GET /Receipts/Create — порожня форма з поточною датою
    [Authorize(Roles = AppRoles.ReceiverOrAdmin)]
    public IActionResult Create()
    {
        var model = new ReceiptEditViewModel { ReceivedAt = TruncateToMinutes(timeProvider.GetLocalNow().DateTime) };
        FillProducts(model);
        return View(model);
    }

    // POST /Receipts/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ReceiverOrAdmin)]
    public IActionResult Create(ReceiptEditViewModel model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                // Хто прийняв — з cookie, а не з форми: підробити це поле неможливо
                var user = userSession.CurrentUser!;
                var id = receiverService.CreateReceipt(model.ToDto(user.Id));

                logger.LogInformation("Receipt {ReceiptId} for product {ProductId} x{Quantity} created by {User}",
                    id, model.ProductId, model.Quantity, user.Username);
                TempData["StatusMessage"] = $"Документ приймання №{id} збережено.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                logger.LogInformation("Business rule violated while creating receipt: {Errors}", ex.Errors);
                AddErrors(ex);
            }
        }

        FillProducts(model);
        return View(model);
    }

    // GET /Receipts/Edit/5
    [Authorize(Roles = AppRoles.ReceiverOrAdmin)]
    public IActionResult Edit(int id)
    {
        var receipt = receiverService.GetReceiptById(id);
        if (receipt == null)
        {
            return NotFound();
        }

        var model = ReceiptEditViewModel.FromDto(receipt);
        FillProducts(model);
        ViewData["ReceiptId"] = id;
        return View(model);
    }

    // POST /Receipts/Edit/5 — id з маршруту, решта з форми
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.ReceiverOrAdmin)]
    public IActionResult Edit(int id, ReceiptEditViewModel model)
    {
        using var scope = logger.BeginScope("Editing receipt {ReceiptId}", id);

        // Документ читаємо з бази: UserId (хто прийняв) не змінюється з форми
        var receipt = receiverService.GetReceiptById(id);
        if (receipt == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                model.ApplyTo(receipt);
                if (!receiverService.UpdateReceipt(receipt))
                {
                    return NotFound();
                }

                logger.LogInformation("Receipt {ReceiptId} updated by {User}", id, User.Identity?.Name);
                TempData["StatusMessage"] = $"Документ приймання №{id} змінено.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                logger.LogInformation("Business rule violated while editing receipt: {Errors}", ex.Errors);
                AddErrors(ex);
            }
        }

        FillProducts(model);
        ViewData["ReceiptId"] = id;
        return View(model);
    }

    // GET /Receipts/Delete/5 — сторінка підтвердження
    [Authorize(Roles = AppRoles.Admin)]
    public IActionResult Delete(int id)
    {
        var model = GetDisplayModel(id);
        return model == null ? NotFound() : View(model);
    }

    // POST /Receipts/Delete/5 — інше ім'я методу, бо сигнатура збігається з GET-дією
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Admin)]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!receiverService.DeleteReceipt(id))
        {
            return NotFound();
        }

        logger.LogInformation("Receipt {ReceiptId} deleted by {User}", id, User.Identity?.Name);
        TempData["StatusMessage"] = $"Документ приймання №{id} видалено.";
        return RedirectToAction(nameof(Index));
    }

    private ReceiptDisplayViewModel? GetDisplayModel(int id)
    {
        var receipt = receiverService.GetReceiptById(id);
        return receipt == null ? null : mapper.Map<ReceiptDisplayViewModel>(receipt);
    }

    // Товари згруповано за категоріями (<optgroup>)
    private void FillProducts(ReceiptEditViewModel model)
    {
        var products = receiverService.GetProducts();
        model.Products = new SelectList(products, nameof(ProductDto.Id), nameof(ProductDto.Name), model.ProductId,
            nameof(ProductDto.CategoryName));
    }

    // Помилки BL — на рівні моделі (без поля): їх показує asp-validation-summary
    private void AddErrors(BusinessRuleException ex)
    {
        foreach (var error in ex.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    private static DateTime TruncateToMinutes(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);
}
