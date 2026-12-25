using Nabz.Api.Services;
using Xunit;

namespace Nabz.Api.Tests;

public sealed class EmbeddingSimilarityTests
{
    [Fact]
    public void Cosine_ReturnsOne_ForIdenticalVectors()
    {
        Assert.Equal(1d, EmbeddingSimilarity.Cosine([1f, 2f, 3f], [1f, 2f, 3f]), 6);
    }

    [Fact]
    public void Cosine_ReturnsZero_ForOrthogonalVectors()
    {
        Assert.Equal(0d, EmbeddingSimilarity.Cosine([1f, 0f], [0f, 1f]), 6);
    }

    [Fact]
    public void Cosine_ReturnsZero_WhenEitherVectorIsZero()
    {
        Assert.Equal(0d, EmbeddingSimilarity.Cosine([0f, 0f], [1f, 1f]));
    }

    [Fact]
    public void Cosine_RejectsDifferentDimensions()
    {
        Assert.Throws<ArgumentException>(() => EmbeddingSimilarity.Cosine([1f], [1f, 2f]));
    }
}
