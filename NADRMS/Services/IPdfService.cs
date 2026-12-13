using NADRMS.Models;

namespace NADRMS.Services
{
    public interface IPdfService
    {
        byte[] GenerateBulkTranscriptPdf(List<TranscriptViewModel> transcripts);
    }
}