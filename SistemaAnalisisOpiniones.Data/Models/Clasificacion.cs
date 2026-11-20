#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class Clasificacion
{
    public int IdClasificacion { get; set; }
    public string NombreClasificacion { get; set; }
    public virtual ICollection<Opinione> Opiniones { get; set; } = new List<Opinione>();
}
