using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

/// <summary>Stands in for an embedded image in history and registry tests.</summary>
internal sealed class EditTestPayload : IEditPayload
{
    public EditTestPayload(string name, long weight)
    {
        Name = name;
        Weight = weight;
    }

    public string Name { get; }

    public long Weight { get; }

    public static EditTestPayload Light(string name)
    {
        return new EditTestPayload(name, 1);
    }

    public override string ToString()
    {
        return Name;
    }
}
