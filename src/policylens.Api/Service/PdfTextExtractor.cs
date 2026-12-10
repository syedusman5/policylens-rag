using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace policylens.Api.Service
{
    public class PdfTextExtractor
    {
        public List<PageText> Extract(Stream pdfStream)
        {
            // Open the PDF document using PdfPig
            using var pdf = PdfDocument.Open(pdfStream);

            // Extract text from each page and return a list of PageText objects
            return pdf.GetPages()
                      .Select(p => new PageText(p.Number, ContentOrderTextExtractor.GetText(p)))
                      .ToList();
        }

    }

    public record PageText(int PageNumber, string Text);
}
