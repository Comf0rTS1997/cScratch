using cScratch.Core.Tools.Encodings;
using cScratch.Core.Tools.Hashing;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Tools;

/// <summary>One algorithm in the hash page's list, with its formatted digest and row actions.</summary>
public sealed class HashRowViewModel
{
    public HashRowViewModel(HashResult result, ToolEncodingFormat format, Action<HashRowViewModel> copy, Action<HashRowViewModel> replace)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(replace);
        HashDescriptor descriptor = result.Descriptor;
        Name = descriptor.DisplayName;
        Family = DescribeFamily(descriptor.Family);
        Details = descriptor.IsExtendableOutput
            ? $"{Family} · {descriptor.OutputBits} bits (default length)"
            : $"{Family} · {descriptor.OutputBits} bits";
        Value = ToolEncodingConverter.Format(result.Hash, format);
        IsBroken = descriptor.IsBroken;
        IsNonCryptographic = !descriptor.IsCryptographic;
        IsExtendableOutput = descriptor.IsExtendableOutput;
        CopyCommand = new RelayCommand(() => copy(this));
        ReplaceCommand = new RelayCommand(() => replace(this));
    }

    public string Name { get; }

    public string Family { get; }

    public string Details { get; }

    public string Value { get; }

    public bool IsBroken { get; }

    public bool IsNonCryptographic { get; }

    public bool IsExtendableOutput { get; }

    public IRelayCommand CopyCommand { get; }

    public IRelayCommand ReplaceCommand { get; }

    public bool Matches(string filter)
    {
        return Name.Contains(filter, StringComparison.OrdinalIgnoreCase) || Family.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }

    private static string DescribeFamily(HashFamily family)
    {
        return family switch
        {
            HashFamily.Md => "MD",
            HashFamily.Sha1 => "SHA-1",
            HashFamily.Sha2 => "SHA-2",
            HashFamily.Sha3 => "SHA-3",
            HashFamily.Keccak => "Keccak",
            HashFamily.Blake => "BLAKE",
            HashFamily.Ripemd => "RIPEMD",
            HashFamily.Gost => "GOST",
            HashFamily.Skein => "Skein",
            HashFamily.Kupyna => "Kupyna",
            HashFamily.Ascon => "Ascon",
            HashFamily.Other => "Other",
            HashFamily.Crc => "CRC",
            HashFamily.Checksum => "Checksum",
            HashFamily.XxHash => "xxHash",
            _ => throw new ArgumentOutOfRangeException(nameof(family), family, "Unknown hash family.")
        };
    }
}
