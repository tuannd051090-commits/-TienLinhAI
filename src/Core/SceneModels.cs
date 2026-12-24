namespace TienLinh;

public enum SceneSpotKind
{
    Stand,
    Sit,
    Read,
    Meditate,
    Sleep,
    View,
    SwordMount,
    SpellCast
}

public enum SceneLayerKind
{
    Background,
    Midground,
    Terrain,
    Foreground,
    CloudLayer,
    WaterLayer,
    ParticleLayer,
    LightingLayer,
    EnvironmentVFX
}

public sealed record NormalizedPoint(double X, double Y)
{
    public NormalizedPoint Clamp() => new(Math.Clamp(X, 0, 1), Math.Clamp(Y, 0, 1));
}

public sealed record NormalizedRect(double X, double Y, double Width, double Height)
{
    public bool Contains(double px, double py) =>
        px >= X && px <= X + Width && py >= Y && py <= Y + Height;
}

public sealed class SceneLayerConfig
{
    public string Id { get; set; } = "";
    public SceneLayerKind Kind { get; set; } = SceneLayerKind.Background;
    public string? AssetPath { get; set; }
    public int ZIndex { get; set; }
    public double Opacity { get; set; } = 1.0;
    public bool Animated { get; set; } = true;
}

public sealed class SceneSpot
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public SceneSpotKind Kind { get; set; } = SceneSpotKind.Stand;
    public double X { get; set; }
    public double Y { get; set; }
    public bool PreferFlipLeft { get; set; }
    public string? Tag { get; set; }
}

public sealed class ScenePath
{
    public string Id { get; set; } = "";
    public List<NormalizedPoint> Points { get; set; } = [];
    public bool IsFlightRoute { get; set; }
}

public sealed class ScenePolygon
{
    public string Id { get; set; } = "";
    public List<NormalizedPoint> Points { get; set; } = [];
}

public sealed class SceneZonePolygon
{
    public string Id { get; set; } = "";
    public SceneSpotKind Kind { get; set; } = SceneSpotKind.Meditate;
    public List<NormalizedPoint> Points { get; set; } = [];
}

public sealed class SceneWeatherConfig
{
    public string DefaultWeather { get; set; } = "Clear";
    public List<string> SupportedWeathers { get; set; } = ["Clear", "Breeze", "Mist", "Petals", "Rain", "Thunder"];
    public double ParticleDensity { get; set; } = 1.0;
}

public sealed class SceneDayNightConfig
{
    public bool FollowSystemClock { get; set; } = true;
    public double FixedHour { get; set; } = 10.0;
    public string MorningTint { get; set; } = "#ffd9e8";
    public string DayTint { get; set; } = "#d8f5f0";
    public string DuskTint { get; set; } = "#f6c8a8";
    public string NightTint { get; set; } = "#3a2d6b";
}

public sealed class SceneDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string EntryHtml { get; set; } = "index.html";
    public int DesignWidth { get; set; } = 1920;
    public int DesignHeight { get; set; } = 1080;
    public int UnlockRealmIndex { get; set; }
    public bool FocusFriendly { get; set; }

    public List<SceneLayerConfig> Layers { get; set; } = [];
    public List<ScenePolygon> WalkablePolygons { get; set; } = [];
    public List<ScenePolygon> BlockedPolygons { get; set; } = [];
    public List<NormalizedRect> IconSafeZones { get; set; } = [];
    public List<NormalizedRect> SpellZones { get; set; } = [];
    public List<ScenePath> Paths { get; set; } = [];
    public List<ScenePath> FlightRoutes { get; set; } = [];
    public List<SceneSpot> Spots { get; set; } = [];
    public List<SceneZonePolygon> ActivityZones { get; set; } = [];
    public SceneWeatherConfig Weather { get; set; } = new();
    public SceneDayNightConfig DayNight { get; set; } = new();
}
