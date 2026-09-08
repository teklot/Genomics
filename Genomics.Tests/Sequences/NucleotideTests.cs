using Genomics.Sequences;

public class NucleotideTests
{
    [Theory]
    [InlineData('A', 'A')]
    [InlineData('a', 'A')]
    [InlineData('G', 'G')]
    [InlineData('t', 'T')]
    public void FromSymbol_Uppercases(char input, char expected) =>
        Assert.Equal(expected, Nucleotide.FromSymbol(input).Symbol);

    [Fact]
    public void Statics_ExposeSymbols()
    {
        Assert.Equal('A', Nucleotide.A.Symbol);
        Assert.Equal('C', Nucleotide.C.Symbol);
        Assert.Equal('G', Nucleotide.G.Symbol);
        Assert.Equal('T', Nucleotide.T.Symbol);
        Assert.Equal('U', Nucleotide.U.Symbol);
    }

    [Fact]
    public void Value_IsAsciiCode() =>
        Assert.Equal(65, Nucleotide.A.Value);

    [Theory]
    [InlineData('A', true)]
    [InlineData('c', true)]
    [InlineData('G', true)]
    [InlineData('t', true)]
    [InlineData('U', false)]
    [InlineData('N', false)]
    [InlineData('*', false)]
    [InlineData('1', false)]
    public void IsDnaSymbol_AcceptsOnlyDnaBases(char symbol, bool expected) =>
        Assert.Equal(expected, Nucleotide.IsDnaSymbol(symbol));

    [Theory]
    [InlineData('A', true)]
    [InlineData('u', true)]
    [InlineData('c', true)]
    [InlineData('G', true)]
    [InlineData('T', false)]
    [InlineData('N', false)]
    public void IsRnaSymbol_AcceptsOnlyRnaBases(char symbol, bool expected) =>
        Assert.Equal(expected, Nucleotide.IsRnaSymbol(symbol));

    [Theory]
    [InlineData('A', true)]
    [InlineData('C', true)]
    [InlineData('D', true)]
    [InlineData('E', true)]
    [InlineData('F', true)]
    [InlineData('H', true)]
    [InlineData('I', true)]
    [InlineData('K', true)]
    [InlineData('L', true)]
    [InlineData('M', true)]
    [InlineData('N', true)]
    [InlineData('P', true)]
    [InlineData('Q', true)]
    [InlineData('R', true)]
    [InlineData('S', true)]
    [InlineData('V', true)]
    [InlineData('W', true)]
    [InlineData('Y', true)]
    [InlineData('w', true)]
    [InlineData('O', false)]
    [InlineData('X', false)]
    [InlineData('B', false)]
    [InlineData('Z', false)]
    [InlineData('U', false)]
    [InlineData('*', false)]
    [InlineData('0', false)]
    public void IsProteinSymbol_AcceptsOnlyStandardResidues(char symbol, bool expected) =>
        Assert.Equal(expected, Nucleotide.IsProteinSymbol(symbol));

    [Fact]
    public void Equality_IsBySymbol()
    {
        Assert.Equal(Nucleotide.A, Nucleotide.FromSymbol('a'));
        Assert.NotEqual(Nucleotide.A, Nucleotide.C);
        Assert.True(Nucleotide.G == Nucleotide.G);
        Assert.True(Nucleotide.T != Nucleotide.A);
    }

    [Fact]
    public void ToString_ReturnsSymbol() =>
        Assert.Equal("A", Nucleotide.A.ToString());
}