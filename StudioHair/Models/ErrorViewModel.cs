namespace StudioHair.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public int StatusCode { get; set; } = 500;

    public string Title { get; set; } = "Algo não saiu como esperado";

    public string Message { get; set; } = "Ocorreu um erro ao processar sua solicitação. Tente novamente em instantes.";
}
