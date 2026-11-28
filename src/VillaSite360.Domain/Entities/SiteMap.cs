using VillaSite360.Domain.Common;

namespace VillaSite360.Domain.Entities;

/// <summary>Site yerleşim planı (görsel genel görünüm) başlığı.</summary>
public class SitePlan : BaseEntity, ISiteScoped
{
    public long SitePlanId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = "Site Yerleşim Planı";
    public int Width { get; set; } = 1400;
    public int Height { get; set; } = 980;
    public string BackgroundMode { get; set; } = "Schematic"; // Schematic | Satellite
    public bool ShowUnitLabels { get; set; } = true;
    public int GridSize { get; set; } = 20;
    public bool SnapToGrid { get; set; } = true;
    public bool ShowGrid { get; set; } = true;

    public ICollection<SitePlanRow> Rows { get; set; } = new List<SitePlanRow>();
    public ICollection<SitePlanObject> Objects { get; set; } = new List<SitePlanObject>();
}

/// <summary>Bitişik villa sırası (ör. 7'şerli sıra ev grubu).</summary>
public class SitePlanRow : BaseEntity, ISiteScoped
{
    public long SitePlanRowId { get; set; }
    public long SiteId { get; set; }
    public long SitePlanId { get; set; }
    public long? BlockId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int UnitCount { get; set; } = 7;
    public double X { get; set; }
    public double Y { get; set; }
    public double Rotation { get; set; }
    public double UnitWidth { get; set; } = 34;
    public double UnitDepth { get; set; } = 44;
    public int SortOrder { get; set; }

    public SitePlan? Plan { get; set; }
    public Block? Block { get; set; }
    public ICollection<SitePlanUnit> Units { get; set; } = new List<SitePlanUnit>();
}

/// <summary>Plandaki tek bir ev yuvası; bir villa ile eşleşebilir.</summary>
public class SitePlanUnit : BaseEntity, ISiteScoped
{
    public long SitePlanUnitId { get; set; }
    public long SiteId { get; set; }
    public long SitePlanRowId { get; set; }
    public int Sequence { get; set; }
    public long? VillaId { get; set; }
    public string? Label { get; set; }

    public SitePlanRow? Row { get; set; }
    public Villa? Villa { get; set; }
}

/// <summary>Plandaki ortak alan / tesis (havuz, market, sosyal tesis, otopark...).</summary>
public class SitePlanObject : BaseEntity, ISiteScoped
{
    public long SitePlanObjectId { get; set; }
    public long SiteId { get; set; }
    public long SitePlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ObjectType { get; set; } = "CommonArea";
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 150;
    public double Height { get; set; } = 90;
    public double Rotation { get; set; }
    public string? Color { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }

    public SitePlan? Plan { get; set; }
}
