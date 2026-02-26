namespace NeastCatalogEditor.Helpers;

public static class PathHelper
{
    public static string GetCatalogPath(string basePath, string subPath)
    {
        return Path.Combine(basePath, "Assets", "_Project", subPath);
    }

    public static string GetRelativePath(string basePath, string fullPath)
    {
        return Path.GetRelativePath(basePath, fullPath);
    }

    public static string NormalizePath(string path)
    {
        return path.Replace('\\', '/');
    }
}
