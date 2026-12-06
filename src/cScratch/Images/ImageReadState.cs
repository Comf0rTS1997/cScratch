namespace cScratch.Images;

/// <summary>How far reading one image has got.</summary>
public enum ImageReadState
{
    Pending,
    Reading,
    Done,
    Failed,

    /// <summary>Stopped because the page closed, and read again when it is shown.</summary>
    Interrupted
}
