using AutoMapper;
using ReceivingSystem.Bll.Dto;
using ReceivingSystem.Bll.Exceptions;
using ReceivingSystem.Bll.Security;
using ReceivingSystem.Dal.Interfaces;
using ReceivingSystem.Dal.Models;

namespace ReceivingSystem.Bll.Services;

public class AuthService : IAuthService
{
    public const int UsernameMaxLength = 50;
    public const int PasswordMinLength = 6;

    private readonly IUserDal _userDal;
    private readonly IRoleDal _roleDal;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IMapper _mapper;

    public AuthService(IUserDal userDal, IRoleDal roleDal, IPasswordHasher passwordHasher, IMapper mapper)
    {
        _userDal = userDal;
        _roleDal = roleDal;
        _passwordHasher = passwordHasher;
        _mapper = mapper;
    }

    public UserDto? ValidateCredentials(string username, string password)
    {
        var user = _userDal.GetByUsername((username ?? string.Empty).Trim());
        if (user is null)
        {
            // Хеш рахуємо й для неіснуючого логіна, щоб час відповіді не підказував, чи існує користувач
            _passwordHasher.Hash(password ?? string.Empty);
            return null;
        }

        return _passwordHasher.Verify(password ?? string.Empty, user.PasswordSalt, user.PasswordHash) ? ToDto(user) : null;
    }

    public int CreateUser(string username, string password, string roleName)
    {
        var login = (username ?? string.Empty).Trim();
        var errors = new List<string>();

        if (login.Length == 0)
        {
            errors.Add("Введіть логін.");
        }
        else if (login.Length > UsernameMaxLength)
        {
            errors.Add($"Логін не може бути довшим за {UsernameMaxLength} символів.");
        }
        else if (_userDal.GetByUsername(login) != null)
        {
            errors.Add($"Логін «{login}» уже зайнятий.");
        }

        if ((password ?? string.Empty).Length < PasswordMinLength)
        {
            errors.Add($"Пароль має містити щонайменше {PasswordMinLength} символів.");
        }

        var role = _roleDal.GetByName(roleName);
        if (role is null)
        {
            errors.Add($"Роль «{roleName}» не існує.");
        }

        if (errors.Count > 0)
        {
            throw new BusinessRuleException(errors);
        }

        var (hash, salt) = _passwordHasher.Hash(password!);
        return _userDal.Add(new User { Username = login, RoleId = role!.Id, PasswordHash = hash, PasswordSalt = salt });
    }

    public IEnumerable<UserDto> GetUsers() => _userDal.GetAll().Select(ToDto).ToList();

    public bool IsReceiver(UserDto user) =>
        string.Equals(user.RoleName, RoleNames.Receiver, StringComparison.OrdinalIgnoreCase);

    private UserDto ToDto(User user)
    {
        var dto = _mapper.Map<UserDto>(user);
        dto.RoleName = _roleDal.GetById(user.RoleId)?.Name ?? string.Empty;
        return dto;
    }
}
