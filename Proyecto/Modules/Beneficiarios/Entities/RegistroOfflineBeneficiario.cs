namespace Proyecto.Modules.Beneficiarios.Entities;

public sealed class RegistroOfflineBeneficiario
{
    public int Id { get; set; }
    public required string UsuarioId { get; set; }
    public Guid IdLocal { get; set; }
    public int BeneficiarioId { get; set; }
    public Beneficiario Beneficiario { get; set; } = null!;
    public required string HuellaContenido { get; set; }
    public DateTimeOffset CreadoUtc { get; set; }
}
