using Microsoft.EntityFrameworkCore;

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class SistemaAnalisisOpinionesContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Opinione>().HasIndex(x => x.IdComment, "uq_opinion_comment").IsUnique()
            .HasFilter("[id_comment] IS NOT NULL");
        modelBuilder.Entity<Opinione>().HasIndex(x => x.IdReview, "uq_opinion_review").IsUnique()
            .HasFilter("[id_review] IS NOT NULL");
        modelBuilder.Entity<Opinione>().HasIndex(x => x.IdEncuesta, "uq_opinion_encuesta").IsUnique()
            .HasFilter("[id_encuesta] IS NOT NULL");
    }
}
