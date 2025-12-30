using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoginAccessAPI.Models
{
    [Table("ccLogLogin")]
    public class CcLogLogin
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "El User_id es obligatorio")]
        public int User_id { get; set; }

        [Required(ErrorMessage = "La Extension es obligatoria")]
        public int Extension { get; set; }

        [Required(ErrorMessage = "El TipoMov es obligatorio")]
        [Range(0, 1, ErrorMessage = "TipoMov debe ser 0 (logout) o 1 (login)")]
        public int TipoMov { get; set; }

        [Required(ErrorMessage = "La fecha es obligatoria")]
        public DateTime fecha { get; set; }

        [ForeignKey("User_id")]
        public virtual CcUser? User { get; set; }
    }
}
