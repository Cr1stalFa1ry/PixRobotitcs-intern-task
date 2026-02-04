using System;
using TestVizWebApp.DTO;

namespace TestVizWebApp.Interfaces;

public interface ICsvImportService
{
    Task<(DatasetUploadResponse, List<Dictionary<string, object>>)> UploadCsvAsync(IFormFile file);
}
