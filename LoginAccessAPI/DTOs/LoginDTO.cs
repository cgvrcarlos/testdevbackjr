using System.ComponentModel.DataAnnotations;

namespace LoginAccessAPI.DTOs
{
    public class LoginCreateDTO
    {
        [Required(ErrorMessage = "El User_id es obligatorio")]
        public int User_id { get; set; }

        [Required(ErrorMessage = "La Extension es obligatoria")]
        public int Extension { get; set; }

        [Required(ErrorMessage = "El TipoMov es obligatorio")]
        [Range(0, 1, ErrorMessage = "TipoMov debe ser 0 (logout) o 1 (login)")]
        public int TipoMov { get; set; }

        public DateTime? fecha { get; set; }
    }

    public class LoginUpdateDTO
    {
        [Required(ErrorMessage = "La Extension es obligatoria")]
        public int Extension { get; set; }

        [Required(ErrorMessage = "El TipoMov es obligatorio")]
        [Range(0, 1, ErrorMessage = "TipoMov debe ser 0 (logout) o 1 (login)")]
        public int TipoMov { get; set; }

        [Required(ErrorMessage = "La fecha es obligatoria")]
        public DateTime fecha { get; set; }
    }

    public class LoginResponseDTO
    {
        public int Id { get; set; }
        public int User_id { get; set; }
        public string? Login { get; set; } // Usuario login name
        public string? NombreCompleto { get; set; } // Nombre completo del usuario
        public string? AreaName { get; set; } // Nombre del área
        public int Extension { get; set; }
        public int TipoMov { get; set; }
        public string TipoMovDescripcion => TipoMov == 1 ? "Login" : "Logout";
        public DateTime fecha { get; set; }
    }
}
