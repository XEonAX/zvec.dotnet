namespace ZVec.Extensions;

/// <summary>
/// Converts text into a sparse vector represented as a dictionary from
/// token index to weight, suitable for storage in a <c>SparseVector</c> field.
/// </summary>
/// <remarks>
/// Implement this interface to plug in BM25, SPLADE, or any other sparse
/// retrieval model. Only non-zero dimensions need to be included in the output.
/// </remarks>
public interface ISparseEmbeddingFunction
{
    /// <summary>Compute a sparse embedding for a single piece of text.</summary>
    /// <param name="text">The text to embed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A dictionary mapping token indices to their non-zero weights.
    /// </returns>
    ValueTask<Dictionary<uint, float>> EmbedAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compute sparse embeddings for a batch of texts. Implementations should
    /// process the batch in a single model call where possible.
    /// </summary>
    /// <param name="texts">The texts to embed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One sparse vector per input text, in input order.</returns>
    ValueTask<Dictionary<uint, float>[]> EmbedBatchAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}
