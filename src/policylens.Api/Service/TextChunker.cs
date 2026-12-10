using System.Text.RegularExpressions;

namespace policylens.Api.Service
{
    public class TextChunker
    {
        public List<TextChunk> ChunkText(IEnumerable<PageText> pages, int chunkSize = 800, int overlap = 150)
        {
            var chunk = new List<TextChunk>();
            int index = 0;

            foreach (var page in pages)
            {
                var text = Regex.Replace(page.Text, @"\s+", " ").Trim();

                if(text.Length == 0) continue;

                // Split the text into chunks with the specified size and overlap
                for(int start = 0; start < text.Length; start += chunkSize - overlap)
                {
                    // Calculate the length of the chunk, ensuring we don't exceed the text length
                    int length = Math.Min(chunkSize, text.Length - start);

                    chunk.Add(new TextChunk(page.PageNumber, index++, text.Substring(start, length)));

                    if(start + length >= text.Length) break;
                }
            }
            return chunk;
        }
    }

    public record TextChunk(int PageNumber, int ChunkIndex, string Content);
}
