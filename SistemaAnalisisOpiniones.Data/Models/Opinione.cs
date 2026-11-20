#nullable disable

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class Opinione
{
    public long IdOpinion { get; set; }
    public int? IdCliente { get; set; }
    public int IdProducto { get; set; }
    public string IdFuente { get; set; }
    public int IdClasificacion { get; set; }
    public long? IdEncuesta { get; set; }
    public string IdReview { get; set; }
    public string IdComment { get; set; }
    public DateOnly Fecha { get; set; }
    public string Comentario { get; set; }
    public short? PuntajeSatisfaccion { get; set; }
    public virtual Clasificacion IdClasificacionNavigation { get; set; }
    public virtual Cliente IdClienteNavigation { get; set; }
    public virtual ComentariosSociale IdCommentNavigation { get; set; }
    public virtual Encuesta IdEncuestaNavigation { get; set; }
    public virtual FuenteDato IdFuenteNavigation { get; set; }
    public virtual Producto IdProductoNavigation { get; set; }
    public virtual ResenasWeb IdReviewNavigation { get; set; }
}
