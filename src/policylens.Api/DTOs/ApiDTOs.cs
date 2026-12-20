namespace policylens.Api.DTOs
{
    public record AskRequest(string Question, Guid? DocumentId = null);
    public record AskResponse(string Answer, List<SourceRef> Sources);
    public record SourceRef(string FileName, int PageNumber, string Snippet);
    public record DocumentSummary(Guid Id, string FileName, int ChunkCount, DateTime UploadedAt);
}
