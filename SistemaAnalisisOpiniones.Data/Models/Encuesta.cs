#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class Encuesta
{
    public long IdEncuesta { get; set; }
    public string IdClienteOrigen { get; set; }
    public string IdProductoOrigen { get; set; }
    public DateOnly Fecha { get; set; }
    public string Comentario { get; set; }
    public string ClasificacionOrigen { get; set; }
    public short? PuntajeSatisfaccion { get; set; }
    public string FuenteOrigen { get; set; }
    public virtual Opinione Opinione { get; set; }
}
