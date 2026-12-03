using AutoMapper;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Mvc.Models;

namespace ReceivingSystem.Mvc.Mapping;

/// <summary>
/// Профіль AutoMapper вебпроєкту: DTO → моделі представлень (лише для показу).
/// Форма редагування мапиться вручну (ReceiptEditViewModel.FromDto/ApplyTo), щоб явно бачити, які поля
/// може змінити користувач (захист від надмірної прив'язки).
/// </summary>
public class DtoToViewModelProfile : Profile
{
    public DtoToViewModelProfile()
    {
        CreateMap<ReceiptDto, ReceiptDisplayViewModel>()
            .ForMember(d => d.Product, opt => opt.MapFrom(s => s.ProductName))
            .ForMember(d => d.Category, opt => opt.MapFrom(s => s.CategoryName))
            .ForMember(d => d.InvoiceNumber, opt => opt.MapFrom(s => s.InvoiceNumber ?? "—"));

        CreateMap<AccessDeniedEntryDto, AccessLogEntryViewModel>()
            .ForMember(d => d.Roles, opt => opt.MapFrom(s => string.IsNullOrEmpty(s.Roles) ? "—" : s.Roles));
    }
}
