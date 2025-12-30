using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoginAccessAPI.Models
{
    [Table("ccUsers")]
    public class CcUser
    {
        [Key]
        public int User_id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Login { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Nombres { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? ApellidoPaterno { get; set; }

        [MaxLength(100)]
        public string? ApellidoMaterno { get; set; }

        [Required]
        [MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public int TipoUser_id { get; set; }

        [Required]
        public int Status { get; set; }

        [Required]
        public DateTime fCreate { get; set; }

        [Required]
        public int IDArea { get; set; }

        public DateTime? LastLoginAttempt { get; set; }

        [ForeignKey("IDArea")]
        public virtual CcRIACat_Area? Area { get; set; }

        public virtual ICollection<CcLogLogin> LogLogins { get; set; } = new List<CcLogLogin>();
    }
}
