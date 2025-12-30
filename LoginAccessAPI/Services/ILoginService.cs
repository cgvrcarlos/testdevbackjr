using LoginAccessAPI.DTOs;

namespace LoginAccessAPI.Services
{
    public interface ILoginService
    {
        Task<IEnumerable<LoginResponseDTO>> GetAllLoginsAsync();
        Task<LoginResponseDTO?> GetLoginByIdAsync(int id);
        Task<LoginResponseDTO> CreateLoginAsync(LoginCreateDTO loginDto);
        Task<LoginResponseDTO?> UpdateLoginAsync(int id, LoginUpdateDTO loginDto);
        Task<bool> DeleteLoginAsync(int id);
    }
}
