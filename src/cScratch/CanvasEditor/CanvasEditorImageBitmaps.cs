using cScratch.Core.Editing;
using Microsoft.Graphics.Canvas;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace cScratch.Editor;

/// <summary>Decodes the images that are in view into Win2D bitmaps in the background and keeps the recently drawn ones, within a budget of pixels.</summary>
internal sealed class CanvasEditorImageBitmaps
{
    /// <summary>Pixels kept in bitmaps, which is about 190 MB; only bitmaps that were not drawn in the latest frame are dropped for it.</summary>
    private const long MaxCachedPixels = 48_000_000;

    /// <summary>Scale difference that is too small to decode an image again for.</summary>
    private const double ScaleTolerance = 0.01;

    private readonly Dictionary<CanvasEditorImageEntry, Slot> slots = [];
    private readonly Func<Func<Task>, Task> guardAsync;
    private readonly Action invalidate;
    private CanvasDevice? device;
    private long frame;
    private long cachedPixels;

    public CanvasEditorImageBitmaps(Func<Func<Task>, Task> guardAsync, Action invalidate)
    {
        ArgumentNullException.ThrowIfNull(guardAsync);
        ArgumentNullException.ThrowIfNull(invalidate);
        this.guardAsync = guardAsync;
        this.invalidate = invalidate;
    }

    /// <summary>Starts a drawing pass; the shared device is read once, since a lost device is replaced by a new one.</summary>
    public void BeginFrame()
    {
        frame++;
        device = CanvasDevice.GetSharedDevice();
    }

    /// <summary>The bitmap of the image, or null while it is being decoded, which also starts that when it has not been; call between BeginFrame and EndFrame.</summary>
    public CanvasBitmap? Get(CanvasEditorImageEntry entry, double rasterizationScale)
    {
        if (!slots.TryGetValue(entry, out Slot? slot))
        {
            slot = new Slot();
            slots[entry] = slot;
        }

        slot.LastUsedFrame = frame;
        if (slot.Bitmap is not null && !ReferenceEquals(slot.Device, device))
        {
            DropBitmap(slot);
        }

        bool isSharp = slot.Bitmap is not null && slot.Scale >= rasterizationScale - ScaleTolerance;
        if (!isSharp && !slot.IsLoading && !slot.IsFailed)
        {
            Start(entry, slot, rasterizationScale);
        }

        return slot.Bitmap;
    }

    /// <summary>Ends a drawing pass and drops the bitmaps that were not drawn in it, oldest first, until the budget is met.</summary>
    public void EndFrame()
    {
        if (cachedPixels <= MaxCachedPixels)
        {
            return;
        }

        IEnumerable<Slot> idle = slots.Values.Where(slot => slot.Bitmap is not null && slot.LastUsedFrame < frame).OrderBy(slot => slot.LastUsedFrame);
        foreach (Slot slot in idle.ToList())
        {
            if (cachedPixels <= MaxCachedPixels)
            {
                return;
            }

            DropBitmap(slot);
        }
    }

    /// <summary>Forgets the image for good, because it left the document.</summary>
    public void Release(CanvasEditorImageEntry entry)
    {
        if (slots.Remove(entry, out Slot? slot))
        {
            DropBitmap(slot);
        }
    }

    public void Clear()
    {
        foreach (Slot slot in slots.Values)
        {
            DropBitmap(slot);
        }

        slots.Clear();
    }

    private static async Task<CanvasBitmap> DecodeAsync(CanvasDevice target, CanvasEditorImageEntry entry, double rasterizationScale)
    {
        using IRandomAccessStream stream = new MemoryStream(entry.EncodedBytes, false).AsRandomAccessStream();
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream);
        EditImageSize size = EditImageDisplay.GetDecodeSize(entry.PixelWidth, entry.PixelHeight, rasterizationScale);
        BitmapTransform transform = new()
        {
            ScaledWidth = (uint)size.Width,
            ScaledHeight = (uint)size.Height,
            InterpolationMode = BitmapInterpolationMode.Fant,
        };
        using SoftwareBitmap pixels = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transform,
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.ColorManageToSRgb);
        return CanvasBitmap.CreateFromSoftwareBitmap(target, pixels);
    }

    private void Start(CanvasEditorImageEntry entry, Slot slot, double rasterizationScale)
    {
        slot.IsLoading = true;
        CanvasDevice target = device ?? CanvasDevice.GetSharedDevice();

        // The task never faults because the guard reports failures itself, so it is safe to leave unobserved.
        _ = guardAsync(() => LoadAsync(entry, slot, target, rasterizationScale));
    }

    private async Task LoadAsync(CanvasEditorImageEntry entry, Slot slot, CanvasDevice target, double rasterizationScale)
    {
        CanvasBitmap bitmap;
        try
        {
            bitmap = await DecodeAsync(target, entry, rasterizationScale);
        }
        catch
        {
            // A failing image is not decoded again on every frame; the guard still reports the failure.
            slot.IsLoading = false;
            slot.IsFailed = true;
            invalidate();
            throw;
        }

        slot.IsLoading = false;
        if (!slots.TryGetValue(entry, out Slot? current) || current != slot)
        {
            bitmap.Dispose();
            return;
        }

        DropBitmap(slot);
        slot.Bitmap = bitmap;
        slot.Device = target;
        slot.Scale = rasterizationScale;
        slot.Pixels = (long)bitmap.SizeInPixels.Width * bitmap.SizeInPixels.Height;
        cachedPixels += slot.Pixels;
        invalidate();
    }

    private void DropBitmap(Slot slot)
    {
        if (slot.Bitmap is null)
        {
            return;
        }

        cachedPixels -= slot.Pixels;
        slot.Bitmap.Dispose();
        slot.Bitmap = null;
        slot.Device = null;
        slot.Pixels = 0;
    }

    private sealed class Slot
    {
        public CanvasBitmap? Bitmap { get; set; }

        public CanvasDevice? Device { get; set; }

        public double Scale { get; set; }

        public long Pixels { get; set; }

        public long LastUsedFrame { get; set; }

        public bool IsLoading { get; set; }

        public bool IsFailed { get; set; }
    }
}
