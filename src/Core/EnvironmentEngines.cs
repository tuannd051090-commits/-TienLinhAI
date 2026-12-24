namespace TienLinh;

public enum WeatherKind
{
    Clear,
    Breeze,
    Mist,
    Petals,
    Rain,
    Thunder
}

public enum DayNightMode
{
    FollowSystemClock,
    Morning,
    Noon,
    Dusk,
    Night,
    CustomHour
}

public sealed class WeatherEngine
{
    readonly SceneEventBus bus;
    public WeatherKind Current { get; private set; } = WeatherKind.Petals;
    public double Intensity { get; private set; } = 1.0;

    public WeatherEngine(SceneEventBus bus)
    {
        this.bus = bus;
    }

    public void SetWeather(WeatherKind kind, double intensity = 1.0, long timestampMs = 0)
    {
        Current = kind;
        Intensity = Math.Clamp(intensity, 0.1, 2.0);
        bus.Publish(new WeatherChangedEvent(kind.ToString(), Intensity, timestampMs));
    }
}

public sealed class DayNightEngine
{
    readonly SceneEventBus bus;
    public DayNightMode Mode { get; private set; } = DayNightMode.FollowSystemClock;
    public double CustomHour { get; private set; } = 10.0;

    public DayNightEngine(SceneEventBus bus)
    {
        this.bus = bus;
    }

    public double ResolveHour(DateTime localNow) => Mode switch
    {
        DayNightMode.Morning => 7.5,
        DayNightMode.Noon => 12.5,
        DayNightMode.Dusk => 17.8,
        DayNightMode.Night => 22.5,
        DayNightMode.CustomHour => Math.Clamp(CustomHour, 0, 23.99),
        _ => localNow.Hour + localNow.Minute / 60.0
    };

    public string ResolvePhase(DateTime localNow)
    {
        double h = ResolveHour(localNow);
        return h switch
        {
            >= 5.0 and < 9.5 => "Morning",
            >= 9.5 and < 16.5 => "Day",
            >= 16.5 and < 19.5 => "Dusk",
            _ => "Night"
        };
    }

    public void SetMode(DayNightMode mode, double customHour = 10.0, long timestampMs = 0)
    {
        Mode = mode;
        CustomHour = Math.Clamp(customHour, 0, 23.99);
        double h = ResolveHour(DateTime.Now);
        string phase = ResolvePhase(DateTime.Now);
        bus.Publish(new DayNightChangedEvent(h, phase, timestampMs));
    }
}
