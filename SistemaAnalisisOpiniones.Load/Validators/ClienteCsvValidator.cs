using System.Net.Mail;
using SistemaAnalisisOpiniones.Load.CsvModels;

namespace SistemaAnalisisOpiniones.Load.Validators;

public class ClienteCsvValidator : IClienteCsvValidator
{
    public bool IsValid(ClienteCsvRecord cliente, out string error)
    {
        if (!int.TryParse(cliente.IdCliente?.Trim(), out var idCliente) || idCliente <= 0)
        {
            error = "IdCliente no es válido.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(cliente.Nombre))
        {
            error = "El nombre es obligatorio.";
            return false;
        }

        if (cliente.Nombre.Trim().Length > 150)
        {
            error = "El nombre supera los 150 caracteres.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(cliente.Email))
        {
            if (cliente.Email.Trim().Length > 150)
            {
                error = "El email supera los 150 caracteres.";
                return false;
            }

            try
            {
                var email = new MailAddress(cliente.Email.Trim());
                if (!string.Equals(email.Address, cliente.Email.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    error = "El formato del email no es válido.";
                    return false;
                }
            }
            catch
            {
                error = "El formato del email no es válido.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }
}
