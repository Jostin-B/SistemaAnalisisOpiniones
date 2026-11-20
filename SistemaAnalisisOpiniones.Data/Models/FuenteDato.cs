#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class FuenteDato
{
    public string IdFuente { get; set; }
    public int IdTipoFuente { get; set; }
    public DateOnly FechaCarga { get; set; }
    public virtual TipoFuente IdTipoFuenteNavigation { get; set; }
    public virtual ICollection<Opinione> Opiniones { get; set; } = new List<Opinione>();
}
