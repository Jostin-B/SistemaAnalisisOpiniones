#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class ResenasWeb
{
    public string IdReview { get; set; }
    public string IdClienteOrigen { get; set; }
    public string IdProductoOrigen { get; set; }
    public DateOnly Fecha { get; set; }
    public string Comentario { get; set; }
    public short? Rating { get; set; }
    public virtual Opinione Opinione { get; set; }
}
