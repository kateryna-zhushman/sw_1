using AutoMapper;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Dal.Models;

namespace ReceivingSystem.Bll.Mapping;

/// <summary>
/// Профіль AutoMapper для BL: сутності DAL ↔ DTO.
/// </summary>
public class EntityToDtoProfile : Profile
{
    public EntityToDtoProfile()
    {
        CreateMap<Category, CategoryDto>();

        // CategoryName у сутності немає: його дописує ReceiverService
        CreateMap<Product, ProductDto>()
            .ForMember(d => d.CategoryName, opt => opt.Ignore());

        // Поля для показу заповнює ReceiverService після мапінгу
        CreateMap<Receipt, ReceiptDto>()
            .ForMember(d => d.ProductName, opt => opt.Ignore())
            .ForMember(d => d.CategoryName, opt => opt.Ignore())
            .ForMember(d => d.ReceivedBy, opt => opt.Ignore());

        // Зворотний напрямок — лише поля, що зберігаються в DAL
        CreateMap<ReceiptDto, Receipt>();

        // Хеш і сіль у DTO не потрапляють; назву ролі дописує AuthService
        CreateMap<User, UserDto>()
            .ForMember(d => d.RoleName, opt => opt.Ignore());

        CreateMap<AccessDeniedEntry, AccessDeniedEntryDto>().ReverseMap();
    }
}
