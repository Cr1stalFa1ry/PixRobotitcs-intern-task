using System.Globalization;
using TestVizWebApp.DTO;
using TestVizWebApp.Interfaces;

namespace TestVizWebApp.Services;

public class CsvImportService : ICsvImportService
{
    public async Task<(DatasetUploadResponse?, List<Dictionary<string, object>>?)> UploadCsvAsync(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        using var reader = new StreamReader(stream);

        var header = await reader.ReadLineAsync();
        if (string.IsNullOrWhiteSpace(header))
            return (null, null);

        var headerRows = header.Split(',').Select(h => h.Trim()).ToArray();
        var data = new List<Dictionary<string, object>>();

        // считываем строке, пока не дойдем до конца файла
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var values = line.Split(',');

            // если количество значений не совпадает с количеством параметров, то считываем след строку
            if (values.Length != headerRows.Length)
                continue;

            var row = new Dictionary<string, object>();

            var hasEmptyCell = false;
            for (int i = 0; i < headerRows.Length; i++)
            {
                var val = values[i].Trim();

                if (string.IsNullOrWhiteSpace(val))
                {
                    hasEmptyCell = true;
                    break;
                }

                // пытаемся распарсить значения по столбцу в double
                if (double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out double number))
                {
                    row[headerRows[i]] = number;
                }
                else
                {
                    row[headerRows[i]] = val;
                }
            }

            // пропускаем строку, если в ней есть хоть 1 пустое поле
            if (hasEmptyCell)
                continue;

            data.Add(row);
        }

        // в контроллере вернем BasRequest, т.к. в файле не оказалось записей
        if (data.Count == 0)
            return (null, null);

        var measureFields = new List<string>();
        var categoryFields = new List<string>();
        var firstRow = data.First();

        foreach (var headerRow in headerRows)
        {
            if (firstRow[headerRow] is double)
                measureFields.Add(headerRow);
            else
                categoryFields.Add(headerRow);
        }

        var response = new DatasetUploadResponse
        {
            Count = data.Count,
            CategoryFields = categoryFields,
            MeasureFields = measureFields
        };

        return (response, data);
    }
}