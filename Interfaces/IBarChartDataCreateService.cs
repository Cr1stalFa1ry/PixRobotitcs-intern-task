using System;
using TestVizWebApp.DTO;

namespace TestVizWebApp.Interfaces;

public interface IBarChartDataCreateService
{
    BarChartResponse CreateDataForBarChart(List<Dictionary<string, object>> dataset, BarChartRequest request);
}
