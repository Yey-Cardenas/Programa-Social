namespace Proyecto.Modules.Staging.Entities;

public sealed record RegistroStaging(
    int NumeroFila,
    int CantidadColumnas,
    int ColumnasEsperadas,
    string Dni,
    string Nombres,
    string Apellidos,
    string Direccion,
    string Comite);
