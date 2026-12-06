using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeReaderTests
{
    private const int NoiseSeed = 11;
    private const int LargeWidth = 4000;
    private const int LargeHeight = 3000;
    private const int LargeLeft = 1500;
    private const int LargeTop = 1200;
    private const int CancelAfterMilliseconds = 20;
    private const int NoiseSide = 2000;
    private const int CornerMarkSide = 4;
    private const int NoisyCodeSide = 1500;
    private const int NoisyCodeOffset = 400;
    private const int BlockNoiseSide = 800;
    private const int ThrowingNoiseSide = 1200;

    private readonly BarcodeGenerator generator = new();
    private readonly BarcodeReader reader = new();

    [Fact]
    public void Read_TwoMatrixAndLinearCodes_FindsBoth()
    {
        BarcodeImage qr = Code(BarcodeFormat.QrCode);
        BarcodeImage ean = Code(BarcodeFormat.Ean13);
        BarcodeImage canvas = BarcodeTestImages.Blank(qr.Width + ean.Width + 60, Math.Max(qr.Height, ean.Height) + 40);
        BarcodeTestImages.Paste(canvas, qr, 20, 20);
        BarcodeTestImages.Paste(canvas, ean, qr.Width + 40, 20);

        IReadOnlyList<BarcodeReadResult> results = reader.Read(canvas, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, result => result.Format == BarcodeFormat.QrCode && result.Text == BarcodeTestSamples.Texts[BarcodeFormat.QrCode]);
        Assert.Contains(results, result => result.Format == BarcodeFormat.Ean13 && result.Text == BarcodeTestSamples.Texts[BarcodeFormat.Ean13]);
    }

    [Fact]
    public void Read_TwoLinearCodesStackedVertically_FindsBoth()
    {
        BarcodeImage first = Code(BarcodeFormat.Code128);
        BarcodeImage second = Code(BarcodeFormat.Code39);
        BarcodeImage canvas = BarcodeTestImages.Blank(Math.Max(first.Width, second.Width) + 40, first.Height + second.Height + 60);
        BarcodeTestImages.Paste(canvas, first, 20, 20);
        BarcodeTestImages.Paste(canvas, second, 20, first.Height + 40);

        IReadOnlyList<BarcodeReadResult> results = reader.Read(canvas, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, result => result.Format == BarcodeFormat.Code128);
        Assert.Contains(results, result => result.Format == BarcodeFormat.Code39);
    }

    [Fact]
    public void Read_TheSameCodeTwice_IsReportedOnce()
    {
        BarcodeImage qr = Code(BarcodeFormat.QrCode);
        BarcodeImage canvas = BarcodeTestImages.Blank((qr.Width * 2) + 60, qr.Height + 40);
        BarcodeTestImages.Paste(canvas, qr, 20, 20);
        BarcodeTestImages.Paste(canvas, qr, qr.Width + 40, 20);

        IReadOnlyList<BarcodeReadResult> results = reader.Read(canvas, CancellationToken.None);

        Assert.Single(results);
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode, 1)]
    [InlineData(BarcodeFormat.QrCode, 2)]
    [InlineData(BarcodeFormat.QrCode, 3)]
    [InlineData(BarcodeFormat.Code128, 1)]
    [InlineData(BarcodeFormat.Code128, 2)]
    [InlineData(BarcodeFormat.Code128, 3)]
    [InlineData(BarcodeFormat.DataMatrix, 1)]
    [InlineData(BarcodeFormat.Aztec, 1)]
    [InlineData(BarcodeFormat.Pdf417, 1)]
    [InlineData(BarcodeFormat.Ean13, 1)]
    public void Read_ImageTurnedByQuarterTurns_StillFindsTheCode(BarcodeFormat format, int quarterTurns)
    {
        BarcodeImage turned = Code(format);
        for (int turn = 0; turn < quarterTurns; turn++)
        {
            turned = BarcodeTestImages.RotateClockwise(turned);
        }

        BarcodeReadResult result = Assert.Single(reader.Read(turned, CancellationToken.None));

        Assert.Equal(format, result.Format);
        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    [Fact]
    public void Read_RotatedLinearCode_ReportsPointsInTheOriginalImage()
    {
        BarcodeImage turned = BarcodeTestImages.RotateClockwise(Code(BarcodeFormat.Code128));

        BarcodeReadResult result = Assert.Single(reader.Read(turned, CancellationToken.None));

        Assert.Equal(2, result.Points.Count);
        Assert.All(result.Points, point =>
        {
            Assert.InRange(point.X, 0, turned.Width);
            Assert.InRange(point.Y, 0, turned.Height);
        });
        Assert.True(Math.Abs(result.Points[0].Y - result.Points[1].Y) > turned.Height / 2);
        Assert.True(Math.Abs(result.Points[0].X - result.Points[1].X) < BarcodeTestSamples.ModuleSize);
    }

    [Fact]
    public void Read_CodePlacedInALargeImage_ReportsPointsInOriginalPixels()
    {
        BarcodeImage qr = Code(BarcodeFormat.QrCode);
        BarcodeImage canvas = BarcodeTestImages.Blank(LargeWidth, LargeHeight);
        BarcodeTestImages.Paste(canvas, qr, LargeLeft, LargeTop);

        BarcodeReadResult result = Assert.Single(reader.Read(canvas, CancellationToken.None));

        Assert.Equal(BarcodeTestSamples.Texts[BarcodeFormat.QrCode], result.Text);
        Assert.NotEmpty(result.Points);
        Assert.All(result.Points, point =>
        {
            Assert.InRange(point.X, LargeLeft, LargeLeft + qr.Width);
            Assert.InRange(point.Y, LargeTop, LargeTop + qr.Height);
        });
    }

    [Theory]
    [InlineData(BarcodeFormat.DataMatrix)]
    [InlineData(BarcodeFormat.Aztec)]
    public void Read_CentreSeekingCodeFarFromTheMiddle_IsStillFound(BarcodeFormat format)
    {
        BarcodeImage code = Code(format);
        BarcodeImage canvas = BarcodeTestImages.Blank(LargeWidth, LargeHeight);
        BarcodeTestImages.Paste(canvas, code, LargeWidth - code.Width - 50, LargeHeight - code.Height - 50);

        BarcodeReadResult result = Assert.Single(reader.Read(canvas, CancellationToken.None));

        Assert.Equal(format, result.Format);
        Assert.Equal(BarcodeTestSamples.Texts[format], result.Text);
    }

    [Fact]
    public void Read_SmallCodeInALargeImageWithContentAtTheEdges_IsFoundAtFullResolution()
    {
        BarcodeGenerateRequest request = BarcodeTestSamples.Request(BarcodeFormat.Code128) with { ModuleSize = 1, Margin = 10 };
        BarcodeImage code = BarcodeTestImages.DecodePng(generator.GeneratePng(request));
        BarcodeImage canvas = BarcodeTestImages.Blank(LargeWidth, LargeHeight);
        BarcodeTestImages.Paste(canvas, code, LargeLeft, LargeTop);
        BarcodeTestImages.FillBlack(canvas, 0, 0, CornerMarkSide, CornerMarkSide);
        BarcodeTestImages.FillBlack(canvas, LargeWidth - CornerMarkSide, LargeHeight - CornerMarkSide, CornerMarkSide, CornerMarkSide);

        IReadOnlyList<BarcodeReadResult> results = reader.Read(canvas, CancellationToken.None);

        Assert.Contains(results, result => result.Text == BarcodeTestSamples.Texts[BarcodeFormat.Code128]);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(64, 64)]
    [InlineData(LargeWidth, LargeHeight)]
    public void Read_BlankImage_ReturnsNothing(int width, int height)
    {
        IReadOnlyList<BarcodeReadResult> results = reader.Read(BarcodeTestImages.Blank(width, height), CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public void Read_FullyTransparentImage_ReturnsNothing()
    {
        var image = new BarcodeImage(100, 100, new byte[100 * 100 * BarcodeTestImages.BytesPerPixel]);

        Assert.Empty(reader.Read(image, CancellationToken.None));
    }

    [Fact]
    public void Read_NoiseImage_ReturnsNothing()
    {
        IReadOnlyList<BarcodeReadResult> results = reader.Read(BarcodeTestImages.Noise(300, 300, NoiseSeed), CancellationToken.None);

        Assert.Empty(results);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 1)]
    [InlineData(4, 2)]
    public void Read_BlackAndWhiteBlockNoise_ReturnsNothing(int block, int seed)
    {
        BarcodeImage noise = BarcodeTestImages.BlockNoise(BlockNoiseSide, BlockNoiseSide, block, seed);

        Assert.Empty(reader.Read(noise, CancellationToken.None));
    }

    [Theory]
    [InlineData(13)]
    [InlineData(21)]
    public void Read_NoiseThatMakesZxingThrowFromItsGs1Decoder_ReturnsNothingInsteadOfThrowing(int seed)
    {
        BarcodeImage noise = BarcodeTestImages.BlockNoise(ThrowingNoiseSide, ThrowingNoiseSide, 1, seed);

        Assert.Empty(reader.Read(noise, CancellationToken.None));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Read_OneCodeAmidNoise_ReportsOnlyThatCode(int block)
    {
        BarcodeImage noise = BarcodeTestImages.BlockNoise(NoisyCodeSide, NoisyCodeSide, block, NoiseSeed);
        BarcodeTestImages.Paste(noise, Code(BarcodeFormat.QrCode), NoisyCodeOffset, NoisyCodeOffset);

        BarcodeReadResult result = Assert.Single(reader.Read(noise, CancellationToken.None));

        Assert.Equal(BarcodeFormat.QrCode, result.Format);
    }

    [Fact]
    public void Read_OneCodeAmidByteNoise_ReportsOnlyThatCode()
    {
        BarcodeImage noise = BarcodeTestImages.Noise(NoisyCodeSide, NoisyCodeSide, NoiseSeed);
        BarcodeTestImages.Paste(noise, Code(BarcodeFormat.QrCode), NoisyCodeOffset, NoisyCodeOffset);

        BarcodeReadResult result = Assert.Single(reader.Read(noise, CancellationToken.None));

        Assert.Equal(BarcodeFormat.QrCode, result.Format);
    }

    [Fact]
    public void Read_MatrixAndLinearCodes_ListsTheMatrixCodeFirst()
    {
        BarcodeImage ean = Code(BarcodeFormat.Ean13);
        BarcodeImage qr = Code(BarcodeFormat.QrCode);
        BarcodeImage canvas = BarcodeTestImages.Blank(ean.Width + qr.Width + 60, Math.Max(qr.Height, ean.Height) + 40);
        BarcodeTestImages.Paste(canvas, ean, 20, 20);
        BarcodeTestImages.Paste(canvas, qr, ean.Width + 40, 20);

        IReadOnlyList<BarcodeReadResult> results = reader.Read(canvas, CancellationToken.None);

        Assert.Equal(BarcodeFormat.QrCode, results[0].Format);
    }

    [Fact]
    public void Read_AlreadyCancelled_Throws()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => reader.Read(Code(BarcodeFormat.QrCode), source.Token));
    }

    [Fact]
    public void Read_CancelledWhileSearching_StopsBetweenPasses()
    {
        BarcodeImage noise = BarcodeTestImages.Noise(NoiseSide, NoiseSide, NoiseSeed);
        using var source = new CancellationTokenSource(TimeSpan.FromMilliseconds(CancelAfterMilliseconds));

        Assert.ThrowsAny<OperationCanceledException>(() => reader.Read(noise, source.Token));
    }

    [Fact]
    public void Read_CancelledWhileTheDecoderRuns_ThrowsInsteadOfReturningItsResults()
    {
        BarcodeImage noisyWithCode = BarcodeTestImages.Noise(NoisyCodeSide, NoisyCodeSide, NoiseSeed);
        BarcodeTestImages.Paste(noisyWithCode, Code(BarcodeFormat.QrCode), NoisyCodeOffset, NoisyCodeOffset);
        using var source = new CancellationTokenSource(TimeSpan.FromMilliseconds(CancelAfterMilliseconds));

        Assert.ThrowsAny<OperationCanceledException>(() => reader.Read(noisyWithCode, source.Token));
    }

    [Fact]
    public void Read_NullImage_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => reader.Read(null!, CancellationToken.None));
    }

    [Theory]
    [InlineData(10, 10, 399)]
    [InlineData(10, 10, 401)]
    [InlineData(10, 10, 0)]
    [InlineData(0, 10, 0)]
    [InlineData(10, 0, 0)]
    [InlineData(-5, 10, 0)]
    public void Read_PixelArrayThatDoesNotMatchTheSize_ThrowsBarcodeException(int width, int height, int length)
    {
        var image = new BarcodeImage(width, height, new byte[length]);

        BarcodeException exception = Assert.Throws<BarcodeException>(() => reader.Read(image, CancellationToken.None));

        Assert.Contains("does not match", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_MissingPixelArray_ThrowsBarcodeException()
    {
        var image = new BarcodeImage(10, 10, null!);

        Assert.Throws<BarcodeException>(() => reader.Read(image, CancellationToken.None));
    }

    private BarcodeImage Code(BarcodeFormat format)
    {
        return BarcodeTestImages.DecodePng(generator.GeneratePng(BarcodeTestSamples.Request(format)));
    }
}
