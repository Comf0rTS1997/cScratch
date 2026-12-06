using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditDropPolicyTests
{
    private const EditDropEffect CopyOrMove = EditDropEffect.Copy | EditDropEffect.Move;

    [Fact]
    public void Choose_OwnDragWithoutCtrl_Moves()
    {
        Assert.Equal(EditDropEffect.Move, EditDropPolicy.Choose(Own(CopyOrMove, false)));
    }

    [Fact]
    public void Choose_OwnDragWithCtrl_Copies()
    {
        Assert.Equal(EditDropEffect.Copy, EditDropPolicy.Choose(Own(CopyOrMove, true)));
    }

    [Fact]
    public void Choose_OwnDragThatAllowsOnlyCopy_CopiesEvenWithoutCtrl()
    {
        Assert.Equal(EditDropEffect.Copy, EditDropPolicy.Choose(Own(EditDropEffect.Copy, false)));
    }

    [Fact]
    public void Choose_OwnDragThatAllowsOnlyMove_RefusesACtrlCopy()
    {
        Assert.Equal(EditDropEffect.None, EditDropPolicy.Choose(Own(EditDropEffect.Move, true)));
    }

    [Theory]
    [InlineData(EditDropEffect.Copy, EditDropEffect.Copy)]
    [InlineData(CopyOrMove, EditDropEffect.Copy)]
    [InlineData(EditDropEffect.Move, EditDropEffect.Move)]
    [InlineData(EditDropEffect.None, EditDropEffect.None)]
    public void Choose_DataFromElsewhere_CopiesUnlessTheSourceAllowsOnlyAMove(EditDropEffect allowed, EditDropEffect expected)
    {
        Assert.Equal(expected, EditDropPolicy.Choose(Outside(allowed, false)));
    }

    [Fact]
    public void Choose_DataFromElsewhereWithCtrl_StillCopies()
    {
        Assert.Equal(EditDropEffect.Copy, EditDropPolicy.Choose(Outside(CopyOrMove, true)));
    }

    [Fact]
    public void Choose_EditingSuspended_RefusesEveryDrop()
    {
        Assert.Equal(EditDropEffect.None, EditDropPolicy.Choose(new EditDropContext(CopyOrMove, false, false, true, false)));
        Assert.Equal(EditDropEffect.None, EditDropPolicy.Choose(new EditDropContext(CopyOrMove, true, false, true, false)));
    }

    [Fact]
    public void Choose_OwnDragOverItsOrigin_RefusesTheDrop()
    {
        Assert.Equal(EditDropEffect.None, EditDropPolicy.Choose(new EditDropContext(CopyOrMove, true, false, false, true)));
        Assert.Equal(EditDropEffect.None, EditDropPolicy.Choose(new EditDropContext(CopyOrMove, true, true, false, true)));
    }

    [Theory]
    [InlineData(EditDropEffect.Copy)]
    [InlineData(CopyOrMove)]
    public void ChooseForFiles_CopyAllowed_Copies(EditDropEffect allowed)
    {
        Assert.Equal(EditDropEffect.Copy, EditDropPolicy.ChooseForFiles(allowed, false));
    }

    [Theory]
    [InlineData(EditDropEffect.Move)]
    [InlineData(EditDropEffect.None)]
    public void ChooseForFiles_CopyNotAllowed_RefusesInsteadOfMoving(EditDropEffect allowed)
    {
        Assert.Equal(EditDropEffect.None, EditDropPolicy.ChooseForFiles(allowed, false));
    }

    [Theory]
    [InlineData(EditDropEffect.Copy)]
    [InlineData(CopyOrMove)]
    public void ChooseForFiles_EditingSuspended_Refuses(EditDropEffect allowed)
    {
        Assert.Equal(EditDropEffect.None, EditDropPolicy.ChooseForFiles(allowed, true));
    }

    private static EditDropContext Own(EditDropEffect allowed, bool isCopyRequested)
    {
        return new EditDropContext(allowed, true, isCopyRequested, false, false);
    }

    private static EditDropContext Outside(EditDropEffect allowed, bool isCopyRequested)
    {
        return new EditDropContext(allowed, false, isCopyRequested, false, false);
    }
}
