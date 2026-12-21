using System.IO;
using System.Windows.Media.Imaging;
using Windows.Storage.Streams;

namespace TopBar.Media;

internal static class CoverReader
{
    public static async Task<BitmapImage?> ReadAsync(IRandomAccessStreamReference reference, CancellationToken token)
    {
        using var source = await reference.OpenReadAsync().AsTask(token);
        if (source.Size is 0 or > 6 * 1024 * 1024) return null;
        using var stream = source.AsStreamForRead();
        var bytes = new byte[(int)source.Size];
        await stream.ReadExactlyAsync(bytes, token);
        return await Task.Run(() =>
        {
            using var input = new MemoryStream(bytes, writable: false);
            var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var frame = decoder.Frames[0];
            if (frame.PixelWidth <= 0 || frame.PixelHeight <= 0 ||
                (long)frame.PixelWidth * frame.PixelHeight > 24_000_000 ||
                frame.PixelHeight > frame.PixelWidth * 4L) return null;
            input.Position = 0;
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = input;
            bitmap.DecodePixelWidth = 256;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }, token);
    }
}
