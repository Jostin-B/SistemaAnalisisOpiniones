#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class TipoFuente
{
    public int IdTipoFuente { get; set; }
    public string NombreTipoFuente { get; set; }
    public virtual ICollection<FuenteDato> FuenteDatos { get; set; } = new List<FuenteDato>();
}
