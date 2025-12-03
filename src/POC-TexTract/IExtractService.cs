namespace POC_TexTract
{
    public interface IExtractService
    {
        Task<string> ExtractTextFromPdfS3Async(string bucketName, string fileName);
        Task<string> ExtractTextFromLocalFileAsync(string localFilePath);
    }
}
