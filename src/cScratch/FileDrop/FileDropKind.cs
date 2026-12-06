namespace cScratch.FileDrop;

/// <summary>What a drag that holds no text offers the editor to insert.</summary>
public enum FileDropKind
{
    /// <summary>Nothing the editor can insert: text, which the editor takes as text, or only folders and files over the size limit.</summary>
    None,
    Images,

    /// <summary>Files whose bytes are inserted as decoded text, whatever they hold.</summary>
    Files
}
