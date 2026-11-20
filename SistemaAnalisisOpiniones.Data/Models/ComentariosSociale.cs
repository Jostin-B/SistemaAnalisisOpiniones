#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class ComentariosSociale
{
    public string IdComment { get; set; }
    public string IdClienteOrigen { get; set; }
    public string IdProductoOrigen { get; set; }
    public string FuenteOrigen { get; set; }
    public DateOnly Fecha { get; set; }
    public string Comentario { get; set; }
    public virtual Opinione Opinione { get; set; }
}
