namespace cScratch.Tests.Privacy;

/// <summary>A framework member that writes, moves or deletes files, registry values or app data.</summary>
/// <param name="TypeName">Declaring type of the member.</param>
/// <param name="MemberPrefixes">Members whose names start with any of these are sinks; an empty prefix matches every member.</param>
/// <param name="ExcludedMembers">Read-only members that a prefix would otherwise catch.</param>
/// <param name="PathArgumentOnly">Only overloads that take a path as their first argument count, because the others wrap an open stream.</param>
internal sealed record PrivacyWriteSink(string TypeName, string[] MemberPrefixes, string[] ExcludedMembers, bool PathArgumentOnly)
{
    public bool Matches(PrivacyIlCall call)
    {
        if (call.TargetType != TypeName || ExcludedMembers.Contains(call.TargetMember, StringComparer.Ordinal))
        {
            return false;
        }

        if (!MemberPrefixes.Any(prefix => call.TargetMember.StartsWith(prefix, StringComparison.Ordinal)))
        {
            return false;
        }

        return !PathArgumentOnly || call.FirstParameterIsString != false;
    }
}
