using System.Numerics;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;

namespace Nusantara.Core.World;

/// <summary>
/// Manages Nusantara Day-Night cycle, Monsoon Wind direction (boosting Jong warships),
/// tropical weather states, and atmospheric ambient lighting for Blitz.Net LightingSystem.
/// </summary>
public sealed class WorldEnvironment
{
    /// <summary>Normalized 0..1 day clock (0.0 = midnight, 0.25 = dawn, 0.50 = noon, 0.78 = dusk).</summary>
    public float TimeOfDay { get; set; } = 0.44f;

    /// <summary>Full day-night cycle length in seconds.</summary>
    public float DayLengthSeconds { get; set; } = 240f;

    public WeatherType Weather { get; set; } = WeatherType.CerahTropis;
    public float WindAngleRadians { get; set; } = 0.45f;
    public float WindStrength { get; set; } = 1.0f;

    private float _weatherTimer = 45f;

    public Vector2 WindDirection => new(MathF.Cos(WindAngleRadians), MathF.Sin(WindAngleRadians));
    public bool IsNight => TimeOfDay < 0.22f || TimeOfDay > 0.80f;
    public bool IsDuskOrDawn => (TimeOfDay >= 0.22f && TimeOfDay < 0.30f) || (TimeOfDay > 0.72f && TimeOfDay <= 0.80f);

    public void Update(float dt, Random rng)
    {
        TimeOfDay = (TimeOfDay + dt / DayLengthSeconds) % 1f;
        WindAngleRadians = (WindAngleRadians + dt * 0.025f) % (MathF.PI * 2f);

        _weatherTimer -= dt;
        if (_weatherTimer <= 0f)
        {
            _weatherTimer = 40f + (float)rng.NextDouble() * 35f;
            int roll = rng.Next(100);
            Weather = roll switch
            {
                < 45 => WeatherType.CerahTropis,
                < 75 => WeatherType.AnginMuson,
                < 90 => WeatherType.BadaiLautSelatan,
                _ => WeatherType.KabutRetakan
            };
            WindStrength = Weather switch
            {
                WeatherType.AnginMuson => 1.45f,
                WeatherType.BadaiLautSelatan => 1.75f,
                _ => 1.0f
            };
        }
    }

    /// <summary>Returns ambient tint color for Blitz.Net LightingSystem.</summary>
    public Color GetAmbientLightColor()
    {
        Color baseColor;
        if (TimeOfDay is >= 0.32f and <= 0.68f)
            baseColor = new Color(242, 238, 224); // Bright tropical Nusantara sun
        else if (TimeOfDay is > 0.68f and <= 0.82f)
        {
            float t = (TimeOfDay - 0.68f) / 0.14f;
            baseColor = LerpColor(new Color(242, 238, 224), new Color(118, 92, 138), t); // Golden volcanic sunset
        }
        else if (TimeOfDay is >= 0.18f and < 0.32f)
        {
            float t = (TimeOfDay - 0.18f) / 0.14f;
            baseColor = LerpColor(new Color(98, 108, 152), new Color(242, 238, 224), t); // Warm dawn
        }
        else
        {
            baseColor = new Color(96, 106, 150); // Mystic night where torches, braziers & rifts shine!
        }

        if (Weather == WeatherType.KabutRetakan)
            baseColor = LerpColor(baseColor, new Color(152, 118, 198), 0.25f);
        else if (Weather == WeatherType.BadaiLautSelatan)
            baseColor = LerpColor(baseColor, new Color(110, 156, 162), 0.22f);

        return baseColor;
    }

    public string GetTimeLabel()
    {
        if (TimeOfDay is >= 0.24f and < 0.42f) return Loc.T("Fajar Nusantara", "Nusantara Dawn");
        if (TimeOfDay is >= 0.42f and < 0.70f) return Loc.T("Siang Khatulistiwa", "Equatorial Noon");
        if (TimeOfDay is >= 0.70f and < 0.82f) return Loc.T("Senja Majapahit", "Majapahit Dusk");
        return Loc.T("Malam Jagat Raya", "Mystic Night");
    }

    public string GetWeatherLabel() => Weather switch
    {
        WeatherType.CerahTropis => Loc.T("Cerah Tropis", "Clear Skies"),
        WeatherType.AnginMuson => Loc.T("Angin Muson (+Layaran)", "Monsoon Winds (+Sail)"),
        WeatherType.BadaiLautSelatan => Loc.T("Badai Laut Selatan", "Southern Sea Squall"),
        WeatherType.KabutRetakan => Loc.T("Kabut Retakan Gaib", "Jagat Raya Rift Mist"),
        _ => ""
    };

    public string GetCompassLabel()
    {
        float deg = (WindAngleRadians * 180f / MathF.PI + 360f) % 360f;
        return deg switch
        {
            < 22.5f or >= 337.5f => "E",
            < 67.5f => "SE",
            < 112.5f => "S",
            < 157.5f => "SW",
            < 202.5f => "W",
            < 247.5f => "NW",
            < 292.5f => "N",
            _ => "NE"
        };
    }

    /// <summary>Sail bonus for ships moving with the Monsoon Wind (up to +30%).</summary>
    public float ComputeMonsoonSpeedBonus(Vector2 moveDir)
    {
        if (moveDir.LengthSquared() < 0.001f) return 1f;
        float align = Vector2.Dot(Vector2.Normalize(moveDir), WindDirection);
        float bonus = Math.Clamp(align * 0.22f * WindStrength, -0.06f, 0.32f);
        return 1f + bonus;
    }

    private static Color LerpColor(Color a, Color b, float t) =>
        new((byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t),
            (byte)255);
}
