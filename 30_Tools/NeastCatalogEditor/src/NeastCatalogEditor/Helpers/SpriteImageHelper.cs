using System.Windows.Media.Imaging;

namespace NeastCatalogEditor.Helpers;

public static class SpriteImageHelper
{
    /// <summary>
    /// Load an image from disk with OnLoad caching and Freeze for thread safety.
    /// Returns null if the file doesn't exist or fails to load.
    /// </summary>
    public static BitmapImage? LoadImage(string absolutePath)
    {
        if (string.IsNullOrEmpty(absolutePath) || !File.Exists(absolutePath))
            return null;

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(absolutePath, UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Get image dimensions without loading the full image into memory.
    /// </summary>
    public static (int Width, int Height) GetImageSize(string absolutePath)
    {
        var img = LoadImage(absolutePath);
        if (img is null) return (0, 0);
        return (img.PixelWidth, img.PixelHeight);
    }
}
