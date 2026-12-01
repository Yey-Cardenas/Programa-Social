namespace Proyecto.Modules.Reportes.Services;

public sealed class ReportCacheVersion
{
    private long _current;

    public long Current => Interlocked.Read(ref _current);

    public void Invalidate() => Interlocked.Increment(ref _current);
}
