using Godot;

namespace Terra.Game.Saves;

/// <summary>
/// The small picture of a save. To read the screen at once would stop the game until the card is ready. So the card
/// sends the pixels some frames later, and another thread makes the picture.
/// </summary>
internal static class SmallPicture
{
    private const int Width = 400;
    private const int Height = 225;

    // The panels are at the edges, so only the middle of the screen counts.
    private const float Middle = 0.66f;

    /// <summary>The picture that is on the screen now. Its bytes come a little later.</summary>
    public static Task<byte[]> Take(Viewport viewport)
    {
        var device = RenderingServer.GetRenderingDevice();
        var texture = device is null ? default : RenderingServer.TextureGetRdTexture(viewport.GetTexture().GetRid());
        if (device is null || !texture.IsValid || device.TextureGetFormat(texture) is not { Format: RenderingDevice.DataFormat.R8G8B8A8Unorm } format)
        {
            return Task.FromResult(TakeNow(viewport));
        }
        var done = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (width, height) = ((int)format.Width, (int)format.Height);
        var error = device.TextureGetDataAsync(texture, 0, Callable.From((byte[] pixels) => done.SetResult(pixels)));
        return error == Error.Ok
            ? done.Task.ContinueWith(task => Small(Image.CreateFromData(width, height, false, Image.Format.Rgba8, task.Result)), TaskScheduler.Default)
            : Task.FromResult(TakeNow(viewport));
    }

    /// <summary>The same, but the game waits for it. There is no later frame when the game closes.</summary>
    public static byte[] TakeNow(Viewport viewport) => viewport.GetTexture().GetImage() is { } image ? Small(image) : [];

    private static byte[] Small(Image image)
    {
        var size = image.GetSize();
        var height = Mathf.RoundToInt(Mathf.Min(size.Y, size.X * Height / (float)Width) * Middle);
        var width = height * Width / Height;
        var part = image.GetRegion(new((size.X - width) / 2, (size.Y - height) / 2, width, height));
        part.Convert(Image.Format.Rgb8);
        part.Resize(Width, Height, Image.Interpolation.Trilinear);
        return part.SaveJpgToBuffer(0.8f);
    }
}
