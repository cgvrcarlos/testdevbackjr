using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoginAccessAPI.Models
{
    [Table("ccRIACat_Areas")]
    public class CcRIACat_Area
    {
        [Key]
        public int IDArea { get; set; }

        [Required]
        [MaxLength(100)]
        public string AreaName { get; set; } = string.Empty;

        [Required]
        public int StatusArea { get; set; }

        [Required]
        public DateTime CreateDate { get; set; }

        // Navegación
        public virtual ICollection<CcUser> Users { get; set; } = new List<CcUser>();
    }
}
