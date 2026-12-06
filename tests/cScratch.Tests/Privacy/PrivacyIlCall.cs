namespace cScratch.Tests.Privacy;

/// <summary>One reference from IL in our code to a member of another assembly.</summary>
/// <param name="CallerType">Outermost declaring type, so async state machines and lambdas count against their owner.</param>
/// <param name="CallerMember">Nested type path and method that contains the reference.</param>
/// <param name="TargetType">Full name of the referenced member's type.</param>
/// <param name="TargetMember">Referenced member name, such as WriteAllText or .ctor.</param>
/// <param name="FirstParameterIsString">Whether the first parameter is a string; null when the signature is too complex to tell.</param>
internal sealed record PrivacyIlCall(string CallerType, string CallerMember, string TargetType, string TargetMember, bool? FirstParameterIsString)
{
    private const string Arrow = " -> ";
    private const string MemberSeparator = ".";

    public string Describe()
    {
        return CallerType + MemberSeparator + CallerMember + Arrow + TargetType + MemberSeparator + TargetMember;
    }
}
