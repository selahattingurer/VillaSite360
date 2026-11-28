namespace VillaSite360.Application.Features.SiteMap;

public record GridSlot(double X, double Y, double Rotation);

/// <summary>Yerleşim planı ızgara hesapları. Hem seed hem otomatik yerleşim kullanır.</summary>
public static class SiteMapLayout
{
    public const int DefaultColumns = 4;
    public const double MarginX = 20;
    public const double MarginY = 70;
    public const double GapX = 40;
    public const double GapY = 48;
    public const double DefaultUnitWidth = 40;
    public const double DefaultUnitDepth = 46;

    public static (int Columns, double RowWidth, double StartX, double StepX) ComputeColumns(
        int canvasWidth, int unitsPerRow, double unitWidth, int columns)
    {
        var rowWidth = Math.Max(20, unitsPerRow * unitWidth);
        var usable = canvasWidth - MarginX * 2;
        var maxColumns = Math.Max(1, (int)Math.Floor((usable + GapX) / (rowWidth + GapX)));
        var cols = Math.Clamp(columns, 1, maxColumns);
        var total = cols * rowWidth + (cols - 1) * GapX;
        var startX = Math.Max(MarginX, (canvasWidth - total) / 2);
        return (cols, rowWidth, startX, rowWidth + GapX);
    }

    public static GridSlot SlotAt(int index, int canvasWidth, int unitsPerRow, double unitWidth, double unitDepth,
        int columns = DefaultColumns)
    {
        var (cols, _, startX, stepX) = ComputeColumns(canvasWidth, unitsPerRow, unitWidth, columns);
        var band = index / cols;
        var col = index % cols;
        var y = MarginY + band * (unitDepth + GapY);
        return new GridSlot(Math.Round(startX + col * stepX, 2), Math.Round(y, 2), 0);
    }

    public static int RequiredHeight(int rowCount, int canvasWidth, int unitsPerRow, double unitDepth,
        double unitWidth, int minimum = 1160, int columns = DefaultColumns)
    {
        var (cols, _, _, _) = ComputeColumns(canvasWidth, unitsPerRow, unitWidth, columns);
        var bands = (int)Math.Ceiling(rowCount / (double)cols);
        var needed = (int)Math.Ceiling(MarginY + bands * (unitDepth + GapY) + 60);
        return Math.Max(minimum, needed);
    }
}
