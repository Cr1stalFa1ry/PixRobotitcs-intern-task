using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Collections.Concurrent;
using TestVizWebApp.DTO;
using TestVizWebApp.Interfaces;
using Microsoft.AspNetCore.Http.HttpResults;

namespace TestVizWebApp.Controllers;

/// <summary>
/// Контроллер для загрузки CSV и генерации столбчатых данных для визуализации.
/// </summary>
[ApiController]
[Route("api/V0")]
public class VizController : ControllerBase
{
    // хранение данных в словаре вместо использования бд
    private static ConcurrentDictionary<int, List<Dictionary<string, object>>> _datasets = new();
    private static int _datasetId;
    
    // сервис загрузки и пасринга данных с файла
    private readonly ICsvImportService _csvImportService;
    public VizController(ICsvImportService csvImportService)
    {
        _csvImportService = csvImportService;
    }

    /// <summary>
    /// Загрузить новый CSV-набор для анализа.
    /// </summary>
    /// <param name="file">CSV-файл</param>
    /// <returns>Результат загрузки, включая списки полей для категорий и мер.</returns>
    [HttpPost("dataset")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UploadCsvAsync([Required] IFormFile file)
    {
        if (file == null)
            return NotFound("Файл отсутсвтует.");
        
        if (file.Length == 0)
            return BadRequest("Файл пуст.");
        
        try
        {
            var (response, newDataset) = await _csvImportService.UploadCsvAsync(file);
            
            int datasetId = _datasets.Count > 0 ? _datasets.Keys.Max() + 1 : 1;

            response.DatasetId = datasetId; 

            _datasets[datasetId] = newDataset;

            return Ok(response);
        }
        catch(Exception ex)
        {
            return BadRequest($"{ex.Message}");
        }
    }

    /// <summary>
    /// Получить агрегированные данные для столбчатой диаграммы.
    /// </summary>
    [HttpPost("viz/bar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BarChartResponse>> GetBarData(
        [FromQuery(Name = "dataset_id")] int datasetId,
        [FromBody] BarChartRequest request)
    {
        if(!_datasets.ContainsKey(datasetId))
            return NotFound($"Файл с данным Id {datasetId} не существует.");

        if (request == null)
            return BadRequest("Не удалось принять запрос.");
        
        var dataset = _datasets[datasetId];
        
        try
        {
            // список всех значений для гистограммы
            var data = new List<BarChartItem>();

            // оси x и y - это соотвественно CategoryField и MeasureField
            var x = request.CategoryField;
            var y = request.Measure.Field;

            // аггрегация: SUM, AVG, COUNT
            var aggregation = request.Measure.Aggregation;

            // опорная линия
            var referenceLine = 0.0d;

            // заполняем список для BarChartItem-ов 
            foreach (var line in dataset)
            {
                var item = new BarChartItem
                {
                    Category = (string)line[x],
                    Measure = (double)line[y]
                };

                data.Add(item);
            }

            // запрос
            var query = data
                .GroupBy(item => item.Category);

            // выбор аггрегации
            var groupedData = aggregation switch
            {
                "SUM" => query.Select(group => new BarChartItem
                {
                    Category = group.Key,
                    Measure = group.Sum(item => item.Measure),
                    Color = group.FirstOrDefault()?.Color
                }).ToList(),
                "AVG" => query.Select(group => new BarChartItem
                {
                    Category = group.Key,
                    Measure = group.Average(item => item.Measure),
                    Color = group.FirstOrDefault()?.Color
                }).ToList(),
                "COUNT" => query.Select(group => new BarChartItem
                {
                    Category = group.Key,
                    Measure = group.Count(),
                    Color = group.FirstOrDefault()?.Color
                }).ToList(),
                _ => query.Select(group => new BarChartItem
                {
                    Category = group.Key,
                    Measure = group.Sum(item => item.Measure),
                    Color = group.FirstOrDefault()?.Color
                }).ToList()
            };

            if (request.ColorCondition != null)
            {
                // оформляем столбики значений цветом при условии GT LT EQ
                foreach (var item in groupedData)
                {
                    _ = request.ColorCondition.Comparison switch
                    {
                        "GT" => item.Measure > request.ColorCondition.Value 
                            ? item.Color = request.ColorCondition.Color : item.Color = null,
                        "LT" => item.Measure < request.ColorCondition.Value 
                            ? item.Color = request.ColorCondition.Color : item.Color = null,
                        "EQ" => item.Measure == request.ColorCondition.Value 
                            ? item.Color = request.ColorCondition.Color : item.Color = null,
                        _ =>  item.Measure <= request.ColorCondition.Value 
                            ? item.Color = request.ColorCondition.Color : item.Color = null
                    };
                }
            }

            if (request.CategoryFilter != null)
            {
                // фильтация по категориям (отдельным элементам столбца категории)
                groupedData = groupedData
                    .Where(item => request.CategoryFilter.Contains(item.Category))
                    .ToList();
            }

            if (request.Top != null)
            {
                // делаем сортировку и берем первые n item-ов
                groupedData = request.Top.OrderSorting switch
                {
                    "DESC" => groupedData
                        .OrderByDescending(item => item.Measure)
                        .Take(request.Top.Count)
                        .ToList(),
                    "ASC" => groupedData
                        .OrderBy(item => item.Measure)
                        .Take(request.Top.Count)
                        .ToList(),
                    _ => groupedData
                        .OrderBy(item => item.Measure)
                        .ToList()
                };
            }
             
            if (request.ReferenceLine > 0)
            {
                // устанавливаем опорную линию между мин и макс значениями меры
                var maxValueItem = groupedData.Select(item => item.Measure).Max();
                var minValueItem = groupedData.Select(item => item.Measure).Min();
                referenceLine = Math.Clamp(request.ReferenceLine, minValueItem, maxValueItem);
            }

            if (request.Sort != null)
            {
                // выбираем по какому полю сортировка: по мере или по категории
                // и выбираем порядок сортровки
                groupedData = (request.Sort.Field, request.Sort.OrderSorting) switch
                {
                    ("measure", "ASC") => groupedData.OrderBy(item => item.Measure).ToList(),
                    ("measure", "DESC") => groupedData.OrderByDescending(item => item.Measure).ToList(),
                    ("category", "ASC") => groupedData.OrderBy(item => item.Category).ToList(),
                    ("category", "DESC") => groupedData.OrderByDescending(item => item.Category).ToList(),
                    _ => groupedData.OrderBy(item => item.Measure).ToList()
                };
            }

            var response = new BarChartResponse
            {
                Data = groupedData,
                ReferenceLine = referenceLine
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
}