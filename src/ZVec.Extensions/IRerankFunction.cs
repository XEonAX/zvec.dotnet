namespace ZVec.Extensions;

/// <summary>
/// Re-scores and reorders a set of candidate <see cref="Document"/> objects
/// returned by an initial vector search.
/// </summary>
/// <remarks>
/// Implement this interface to integrate cross-encoder rerankers, LLM-based
/// reranking, or any custom relevance scoring logic. The reranker receives the
/// original query text and the candidate documents, and returns a new ordered
/// list with updated scores.
/// </remarks>
public interface IRerankFunction
{
    /// <summary>
    /// Rerank <paramref name="candidates"/> with respect to <paramref name="query"/>.
    /// </summary>
    /// <param name="query">The original user query text.</param>
    /// <param name="candidates">
    /// Candidate documents from the initial ANN search, in retrieval order.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The same documents in descending relevance order with updated
    /// <see cref="RankedDocument.Score"/> values.
    /// </returns>
    ValueTask<IReadOnlyList<RankedDocument>> RerankAsync(
        string query,
        IReadOnlyList<Document> candidates,
        CancellationToken cancellationToken = default);
}

/// <summary>A candidate document together with its reranker score.</summary>
/// <param name="Document">The source document.</param>
/// <param name="Score">Relevance score assigned by the reranker (higher is better).</param>
public record RankedDocument(Document Document, float Score);
