using Amazon.Textract;
using Amazon.Textract.Model;
using System.Text;

namespace POC_TexTract
{
    public class ExtractService : IExtractService
    {
        public async Task<string> ExtractTextFromLocalFileAsync(string localFilePath)
        {
            byte[] fileBytes = null!;

            var test = File.Exists(localFilePath);
            var test2 = Path.GetExtension(localFilePath);

            try
            {
                // 1. Read the file bytes from your local disk
                fileBytes = await File.ReadAllBytesAsync(localFilePath);
            }
            catch (Exception)
            {

                throw;
            }


            // 2. Initialize the Textract Client
            var textractClient = new AmazonTextractClient();

            // 3. Create the request using a MemoryStream of the file bytes
            // Note: We use 'DetectDocumentTextRequest' for synchronous processing
            using var memoryStream = new MemoryStream(fileBytes);

            var request = new DetectDocumentTextRequest
            {
                Document = new Document
                {
                    Bytes = memoryStream
                }
            };

            try
            {
                // 4. Call the API directly (returns results immediately)
                var response = await textractClient.DetectDocumentTextAsync(request);

                // 5. Process the blocks
                var extractedText = new StringBuilder();
                foreach (var block in response.Blocks)
                {
                    if (block.BlockType == BlockType.LINE)
                    {
                        extractedText.AppendLine(block.Text);
                    }
                }

                return extractedText.ToString();
            }
            catch (UnsupportedDocumentException)
            {
                return "Error: The document format is not supported or the PDF has more than 1 page.";
            }
        }

        public async Task<string> ExtractTextFromPdfS3Async(string bucketName, string fileName)
        {
            // 1. Initialize the Textract Client (ensure your AWS credentials are configured locally or via IAM role)
            var textractClient = new AmazonTextractClient();

            // 2. Start the asynchronous text detection job
            var startRequest = new StartDocumentTextDetectionRequest
            {
                DocumentLocation = new DocumentLocation
                {
                    S3Object = new S3Object
                    {
                        Bucket = bucketName,
                        Name = fileName
                    }
                }
            };

            var startResponse = await textractClient.StartDocumentTextDetectionAsync(startRequest);
            string jobId = startResponse.JobId;

            Console.WriteLine($"Job started with ID: {jobId}");

            // 3. Poll the job status until it is SUCCEEDED
            GetDocumentTextDetectionResponse getResponse = null;
            string jobStatus = "IN_PROGRESS";

            while (jobStatus == "IN_PROGRESS")
            {
                // Wait a bit before checking again to avoid throttling (e.g., 2 seconds)
                await Task.Delay(2000);

                var getRequest = new GetDocumentTextDetectionRequest { JobId = jobId };
                getResponse = await textractClient.GetDocumentTextDetectionAsync(getRequest);
                jobStatus = getResponse.JobStatus;

                Console.WriteLine($"Job Status: {jobStatus}");
            }

            if (jobStatus != "SUCCEEDED")
            {
                throw new Exception($"Textract job failed with status: {jobStatus}");
            }

            // 4. Extract and aggregate the text from the result blocks
            var extractedText = new StringBuilder();

            // Textract might return results in pages (pagination), so we may need to loop through NextToken
            // For simplicity, this snippet processes the first page of results returned by the final poll.
            // In a production app, checking 'getResponse.NextToken' is required for very large docs.
            foreach (var block in getResponse.Blocks)
            {
                // 'LINE' blocks represent lines of text. 'WORD' represents individual words.
                if (block.BlockType == BlockType.LINE)
                {
                    extractedText.AppendLine(block.Text);
                }
            }

            return extractedText.ToString();
        }
    }
}
