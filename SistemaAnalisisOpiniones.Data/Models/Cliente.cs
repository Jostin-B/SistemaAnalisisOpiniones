#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class Cliente
{
    public int IdCliente { get; set; }
    public string Nombre { get; set; }
    public string Email { get; set; }
    public virtual ICollection<Opinione> Opiniones { get; set; } = new List<Opinione>();
}
