#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class Producto
{
    public int IdProducto { get; set; }
    public int IdCategoria { get; set; }
    public string Nombre { get; set; }
    public virtual Categorium IdCategoriaNavigation { get; set; }
    public virtual ICollection<Opinione> Opiniones { get; set; } = new List<Opinione>();
}
