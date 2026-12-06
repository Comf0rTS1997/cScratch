using cScratch.Core.Scripting;

namespace cScratch.Core.Search;

public interface IScriptSearch
{
    IReadOnlyList<Script> Search(IReadOnlyList<Script> scripts, string query);
}
