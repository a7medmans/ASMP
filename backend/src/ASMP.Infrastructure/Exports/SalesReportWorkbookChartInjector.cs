using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.Drawing.Spreadsheet;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using ChartFormula = DocumentFormat.OpenXml.Drawing.Charts.Formula;
using ChartIndex = DocumentFormat.OpenXml.Drawing.Charts.Index;
using ChartValues = DocumentFormat.OpenXml.Drawing.Charts.Values;
using XdrFromMarker = DocumentFormat.OpenXml.Drawing.Spreadsheet.FromMarker;
using XdrToMarker = DocumentFormat.OpenXml.Drawing.Spreadsheet.ToMarker;
using XdrGraphicFrame = DocumentFormat.OpenXml.Drawing.Spreadsheet.GraphicFrame;
using XdrNonVisualGraphicFrameProperties = DocumentFormat.OpenXml.Drawing.Spreadsheet.NonVisualGraphicFrameProperties;
using XdrNonVisualDrawingProperties = DocumentFormat.OpenXml.Drawing.Spreadsheet.NonVisualDrawingProperties;
using XdrNonVisualGraphicFrameDrawingProperties = DocumentFormat.OpenXml.Drawing.Spreadsheet.NonVisualGraphicFrameDrawingProperties;

namespace ASMP.Infrastructure.Exports;

internal enum ReportChartKind { Pie, Line }

internal sealed record ReportSheetChartSpec(
    string SheetName,
    ReportChartKind Kind,
    int DataFirstRow,
    int DataLastRow,
    int CategoryColumn,
    int ValueColumn,
    string Title);

/// <summary>يضيف مخططات Excel أصلية بعد إنشاء الملف بـ ClosedXML (لا يدعم المخططات).</summary>
internal static class SalesReportWorkbookChartInjector
{
    private const long ChartExtentCx = 5486400L; // ~15 cm
    private const long ChartExtentCy = 3200400L; // ~8.9 cm

    public static byte[] Inject(byte[] workbookBytes, IReadOnlyList<ReportSheetChartSpec> specs)
    {
        if (specs.Count == 0)
            return workbookBytes;

        try
        {
            using var ms = new MemoryStream();
            ms.Write(workbookBytes, 0, workbookBytes.Length);
            ms.Position = 0;

            using (var doc = SpreadsheetDocument.Open(ms, true))
            {
                var wbPart = doc.WorkbookPart;
                if (wbPart?.Workbook?.Sheets == null)
                    return workbookBytes;

                foreach (var spec in specs)
                {
                    if (spec.DataLastRow < spec.DataFirstRow)
                        continue;

                    var sheet = wbPart.Workbook.Sheets.Elements<Sheet>()
                        .FirstOrDefault(s => string.Equals(s.Name?.Value, spec.SheetName, StringComparison.Ordinal));
                    if (sheet?.Id?.Value == null)
                        continue;

                    var wsPart = (WorksheetPart)wbPart.GetPartById(sheet.Id.Value);
                    switch (spec.Kind)
                    {
                        case ReportChartKind.Pie:
                            AddPieChart(wsPart, spec);
                            break;
                        case ReportChartKind.Line:
                            AddLineChart(wsPart, spec);
                            break;
                    }
                }

                wbPart.Workbook.Save();
            }

            return ms.ToArray();
        }
        catch
        {
            return workbookBytes;
        }
    }

    private static void AddPieChart(WorksheetPart wsPart, ReportSheetChartSpec spec) =>
        AddChart(wsPart, spec, isLine: false);

    private static void AddLineChart(WorksheetPart wsPart, ReportSheetChartSpec spec) =>
        AddChart(wsPart, spec, isLine: true);

    private static void AddChart(WorksheetPart wsPart, ReportSheetChartSpec spec, bool isLine)
    {
        var drawingsPart = wsPart.DrawingsPart ?? wsPart.AddNewPart<DrawingsPart>();
        AttachDrawingReference(wsPart, drawingsPart);

        var chartPart = drawingsPart.AddNewPart<ChartPart>();
        var chartSpace = new ChartSpace();
        chartSpace.Append(new EditingLanguage { Val = "ar-SA" });
        chartSpace.Append(new RoundedCorners { Val = false });

        var chart = new DocumentFormat.OpenXml.Drawing.Charts.Chart();
        chart.Append(new Title(
            new ChartText(
                new RichText(
                    new BodyProperties(),
                    new ListStyle(),
                    new Paragraph(
                        new DocumentFormat.OpenXml.Drawing.Run(
                            new DocumentFormat.OpenXml.Drawing.Text(spec.Title)))))));

        var catFormula = RangeFormula(spec.SheetName, spec.CategoryColumn, spec.DataFirstRow, spec.DataLastRow);
        var valFormula = RangeFormula(spec.SheetName, spec.ValueColumn, spec.DataFirstRow, spec.DataLastRow);

        var plotArea = new PlotArea(new Layout());

        if (isLine)
        {
            const uint catAxisId = 48650112u;
            const uint valAxisId = 48672768u;

            var lineChart = new LineChart(
                new Grouping { Val = GroupingValues.Standard },
                new VaryColors { Val = false },
                new AxisId { Val = catAxisId },
                new AxisId { Val = valAxisId });

            lineChart.Append(new LineChartSeries(
                new ChartIndex { Val = 0u },
                new Order { Val = 0u },
                new SeriesText(new NumericValue("صافي المبيعات")),
                new CategoryAxisData(CreateStringReference(catFormula)),
                new ChartValues(CreateNumberReference(valFormula)),
                new Smooth { Val = false },
                new Marker { Symbol = new Symbol { Val = MarkerStyleValues.Circle } }));

            plotArea.Append(new CategoryAxis(
                new AxisId { Val = catAxisId },
                new Scaling(new Orientation { Val = DocumentFormat.OpenXml.Drawing.Charts.OrientationValues.MinMax }),
                new AxisPosition { Val = AxisPositionValues.Bottom },
                new TickLabelPosition { Val = TickLabelPositionValues.NextTo },
                new CrossingAxis { Val = valAxisId },
                new Crosses { Val = CrossesValues.AutoZero },
                new AutoLabeled { Val = true },
                new LabelAlignment { Val = LabelAlignmentValues.Center },
                new LabelOffset { Val = 100 }));

            plotArea.Append(new ValueAxis(
                new AxisId { Val = valAxisId },
                new Scaling(new Orientation { Val = DocumentFormat.OpenXml.Drawing.Charts.OrientationValues.MinMax }),
                new AxisPosition { Val = AxisPositionValues.Left },
                new MajorGridlines(),
                new DocumentFormat.OpenXml.Drawing.Charts.NumberingFormat { FormatCode = "#,##0", SourceLinked = true },
                new TickLabelPosition { Val = TickLabelPositionValues.NextTo },
                new CrossingAxis { Val = catAxisId },
                new Crosses { Val = CrossesValues.AutoZero },
                new CrossBetween { Val = CrossBetweenValues.Between }));

            plotArea.Append(lineChart);
        }
        else
        {
            var pieChart = new PieChart();
            pieChart.Append(new PieChartSeries(
                new ChartIndex { Val = 0u },
                new Order { Val = 0u },
                new SeriesText(new NumericValue("الإيراد")),
                new CategoryAxisData(CreateStringReference(catFormula)),
                new ChartValues(CreateNumberReference(valFormula))));
            plotArea.Append(pieChart);
        }

        chart.Append(plotArea);
        chart.Append(new Legend(new LegendPosition { Val = LegendPositionValues.Bottom }, new Layout()));
        chart.Append(new PlotVisibleOnly { Val = true });

        chartSpace.Append(chart);
        chartPart.ChartSpace = chartSpace;

        PlaceChart(drawingsPart, chartPart, spec.DataLastRow + 2, 1, spec.DataLastRow + 22, 9);
    }

    /// <summary>يربط جزء الرسم بالورقة دون إعادة حفظ Worksheet (تسبب تلف XML مع ClosedXML).</summary>
    private static void AttachDrawingReference(WorksheetPart wsPart, DrawingsPart drawingsPart)
    {
        if (wsPart.Worksheet.GetFirstChild<Drawing>() != null)
            return;

        var drawing = new Drawing { Id = wsPart.GetIdOfPart(drawingsPart) };
        var tableParts = wsPart.Worksheet.GetFirstChild<TableParts>();
        if (tableParts != null)
            wsPart.Worksheet.InsertBefore(drawing, tableParts);
        else
            wsPart.Worksheet.Append(drawing);
    }

    private static StringReference CreateStringReference(string formula) =>
        new(new ChartFormula { Text = formula });

    private static NumberReference CreateNumberReference(string formula) =>
        new(new ChartFormula { Text = formula });

    private static void PlaceChart(DrawingsPart drawingsPart, ChartPart chartPart, int fromRow, int fromCol, int toRow, int toCol)
    {
        var worksheetDrawing = drawingsPart.WorksheetDrawing ?? new WorksheetDrawing();
        if (drawingsPart.WorksheetDrawing == null)
            drawingsPart.WorksheetDrawing = worksheetDrawing;

        var chartRef = drawingsPart.GetIdOfPart(chartPart);
        var twoCellAnchor = new TwoCellAnchor(
            new XdrFromMarker(
                new ColumnId((fromCol - 1).ToString()),
                new ColumnOffset("0"),
                new RowId((fromRow - 1).ToString()),
                new RowOffset("0")),
            new XdrToMarker(
                new ColumnId((toCol - 1).ToString()),
                new ColumnOffset("0"),
                new RowId((toRow - 1).ToString()),
                new RowOffset("0")),
            new XdrGraphicFrame(
                new XdrNonVisualGraphicFrameProperties(
                    new XdrNonVisualDrawingProperties { Id = 2u, Name = "Chart" },
                    new XdrNonVisualGraphicFrameDrawingProperties()),
                new Transform(new Offset { X = 0, Y = 0 }, new Extents { Cx = ChartExtentCx, Cy = ChartExtentCy }),
                new Graphic(
                    new GraphicData(new ChartReference { Id = chartRef })
                    {
                        Uri = "http://schemas.openxmlformats.org/drawingml/2006/chart",
                    })),
            new ClientData());

        worksheetDrawing.Append(twoCellAnchor);
    }

    private static string RangeFormula(string sheetName, int column, int firstRow, int lastRow)
    {
        var col = ColumnLetter(column);
        var escaped = sheetName.Contains('\'') || sheetName.Any(c => c > 127)
            ? $"'{sheetName.Replace("'", "''")}'"
            : sheetName;
        return $"{escaped}!${col}${firstRow}:${col}${lastRow}";
    }

    private static string ColumnLetter(int column)
    {
        var s = "";
        var c = column;
        while (c > 0)
        {
            c--;
            s = (char)('A' + c % 26) + s;
            c /= 26;
        }
        return s;
    }
}
