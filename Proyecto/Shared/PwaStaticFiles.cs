using Microsoft.AspNetCore.StaticFiles;

namespace Proyecto.Shared;

public static class PwaStaticFiles
{
    public static FileExtensionContentTypeProvider CreateContentTypeProvider()
    {
        var provider = new FileExtensionContentTypeProvider();
        provider.Mappings[".webmanifest"] = "application/manifest+json";
        return provider;
    }
}
