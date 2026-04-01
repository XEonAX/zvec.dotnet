namespace ZVec.Extensions;

/// <summary>
/// Converts text (or other input) into a dense floating-point vector suitable
/// for storage in a <c>DenseVector</c> field.
/// </summary>
/// <remarks>
/// Implement this interface to plug any embedding model into your pipeline.
/// Typical implementations wrap a local ONNX model, an HTTP call to an
/// embedding API (OpenAI, Azure AI, Cohere, etc.), or a vectorization SDK.
/// </remarks>
public interface IDenseEmbeddingFunction
{
    /// <summary>The output dimensionality of embeddings produced by this function.</summary>
    int Dimension { get; }

    /// <summary>Compute an embedding for a single piece of text.</summary>
    /// <param name="text">The text to embed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A float array of length <see cref="Dimension"/>.</returns>
    ValueTask<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compute embeddings for a batch of texts. Implementations should
    /// process the batch in a single model call where possible.
    /// </summary>
    /// <param name="texts">The texts to embed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One embedding array per input text, in input order.</returns>
    ValueTask<float[][]> EmbedBatchAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}
