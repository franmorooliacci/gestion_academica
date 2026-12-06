namespace GestionAcademica.Application.Models;

/// <summary>Archivo PDF generado por el backend, listo para descargar.</summary>
public sealed record ArchivoPdf(byte[] Contenido, string NombreArchivo, string ContentType);
