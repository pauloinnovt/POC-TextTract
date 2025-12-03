using Microsoft.AspNetCore.Mvc;

namespace POC_TexTract.Controllers
{
    public class HomeController(IExtractService extractService, IWebHostEnvironment environment) : Controller
    {
        private readonly IWebHostEnvironment environment = environment;
        private readonly IExtractService extractService = extractService;

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Teste()
        {
            string filePath = Path.Combine(environment.ContentRootPath, "Files", "BOLETO_337689.pdf");

            return Ok(await extractService.ExtractTextFromLocalFileAsync(filePath));
        }

    }
}
