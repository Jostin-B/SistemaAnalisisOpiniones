using SistemaAnalisisOpiniones.Load.CsvModels;

namespace SistemaAnalisisOpiniones.Load.Validators;

public interface IClienteCsvValidator
{
    bool IsValid(ClienteCsvRecord cliente, out string error);
}
