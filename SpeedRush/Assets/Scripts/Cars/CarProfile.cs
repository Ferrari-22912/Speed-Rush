using System;
using UnityEngine;

public enum CarBrand { BMW = 0, Mercedes = 1 }

// Coupe = 0 and Sedan = 1 keep their original values (serialised data compatibility).
public enum CarBodyStyle { Coupe = 0, Sedan = 1, Supercar = 2, Muscle = 3, Suv = 4, Racing = 5, Luxury = 6 }

/// <summary>
/// A car the player can drive: brand, model name, body style, paint, a short spec line,
/// a category and four 0-100 display statistics (speed, acceleration, handling, braking).
/// </summary>
[Serializable]
public class CarProfile
{
    public CarBrand brand;
    public string model;
    public CarBodyStyle bodyStyle;
    public Color paint;
    public string specLine;

    [Tooltip("Shown on the car selection screen: Sports Car, Supercar, Luxury Sedan, SUV, Racing Car...")]
    public string category = "Sports Car";
    [Range(0f, 100f)] public float topSpeed = 75f;
    [Range(0f, 100f)] public float acceleration = 75f;
    [Range(0f, 100f)] public float handling = 75f;
    [Range(0f, 100f)] public float braking = 75f;

    public CarProfile(CarBrand brand, string model, CarBodyStyle bodyStyle, Color paint, string specLine)
        : this(brand, model, bodyStyle, paint, specLine, "Sports Car", 75f, 75f, 75f, 75f)
    {
    }

    public CarProfile(CarBrand brand, string model, CarBodyStyle bodyStyle, Color paint, string specLine,
        string category, float topSpeed, float acceleration, float handling, float braking)
    {
        this.brand = brand;
        this.model = model;
        this.bodyStyle = bodyStyle;
        this.paint = paint;
        this.specLine = specLine;
        this.category = category;
        this.topSpeed = topSpeed;
        this.acceleration = acceleration;
        this.handling = handling;
        this.braking = braking;
    }

    public string BrandName { get { return brand == CarBrand.BMW ? "BMW" : "Mercedes-Benz"; } }
    public string DisplayName { get { return model; } }
}

/// <summary>
/// The player's garage. The selected car is stored in PlayerPrefs so the choice survives scene changes
/// and restarts. The list is data-driven - add a CarProfile to add a car.
/// The first four entries keep their original order so existing saved selections still point at the same car.
/// </summary>
public static class CarCatalog
{
    public const string SelectedKey = "speedrush.selectedCar";

    static readonly CarProfile[] cars = new CarProfile[]
    {
        new CarProfile(CarBrand.BMW, "BMW M4 Competition", CarBodyStyle.Coupe,
            new Color(0.05f, 0.22f, 0.58f), "3.0L twin-turbo  |  503 hp",
            "Sports Car", 78f, 74f, 80f, 76f),
        new CarProfile(CarBrand.BMW, "BMW M5 Competition", CarBodyStyle.Sedan,
            new Color(0.88f, 0.88f, 0.90f), "4.4L V8  |  616 hp",
            "Luxury Sedan", 82f, 76f, 72f, 78f),
        new CarProfile(CarBrand.Mercedes, "Mercedes-AMG GT 63 S", CarBodyStyle.Supercar,
            new Color(0.34f, 0.35f, 0.37f), "4.0L V8 biturbo  |  630 hp",
            "Supercar", 86f, 82f, 84f, 82f),
        new CarProfile(CarBrand.Mercedes, "Mercedes-AMG C63 S", CarBodyStyle.Muscle,
            new Color(0.55f, 0.05f, 0.07f), "4.0L V8 biturbo  |  503 hp",
            "Muscle", 80f, 80f, 70f, 74f),
        new CarProfile(CarBrand.BMW, "BMW M8 Competition", CarBodyStyle.Supercar,
            new Color(0.10f, 0.30f, 0.16f), "4.4L V8  |  617 hp",
            "Supercar", 88f, 83f, 85f, 84f),
        new CarProfile(CarBrand.BMW, "BMW M3 Competition", CarBodyStyle.Sedan,
            new Color(0.95f, 0.75f, 0.10f), "3.0L twin-turbo  |  503 hp",
            "Sports Sedan", 79f, 75f, 82f, 78f),
        new CarProfile(CarBrand.BMW, "BMW M2 CS", CarBodyStyle.Coupe,
            new Color(0.36f, 0.10f, 0.46f), "3.0L twin-turbo  |  444 hp",
            "Sports Car", 72f, 70f, 86f, 74f),
        new CarProfile(CarBrand.BMW, "BMW X6 M", CarBodyStyle.Suv,
            new Color(0.05f, 0.05f, 0.06f), "4.4L V8  |  600 hp",
            "SUV", 70f, 66f, 64f, 72f),
        new CarProfile(CarBrand.BMW, "BMW M4 GT3", CarBodyStyle.Racing,
            new Color(0.90f, 0.90f, 0.92f), "3.0L twin-turbo  |  590 hp",
            "Racing Car", 90f, 86f, 92f, 90f),
        new CarProfile(CarBrand.BMW, "BMW M760Li", CarBodyStyle.Luxury,
            new Color(0.72f, 0.66f, 0.55f), "6.6L V12  |  601 hp",
            "Luxury Sedan", 84f, 70f, 66f, 80f)
    };

    public static CarProfile[] All { get { return cars; } }
    public static int Count { get { return cars.Length; } }

    public static int SelectedIndex
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, cars.Length - 1); }
        set
        {
            PlayerPrefs.SetInt(SelectedKey, Mathf.Clamp(value, 0, cars.Length - 1));
            PlayerPrefs.Save();
        }
    }

    public static CarProfile Selected { get { return cars[SelectedIndex]; } }

    public static CarProfile Next()
    {
        SelectedIndex = (SelectedIndex + 1) % cars.Length;
        return Selected;
    }

    public static CarProfile Previous()
    {
        SelectedIndex = (SelectedIndex - 1 + cars.Length) % cars.Length;
        return Selected;
    }

    /// <summary>Creates a profile for an AI car from its display name and paint colour.</summary>
    public static CarProfile ForAIName(string racerName, Color paint)
    {
        string name = string.IsNullOrEmpty(racerName) ? "AI Racer" : racerName;
        string lower = name.ToLowerInvariant();
        CarBrand brand = lower.Contains("mercedes") ? CarBrand.Mercedes : CarBrand.BMW;
        CarBodyStyle style = (lower.Contains("m5") || lower.Contains("c63")) ? CarBodyStyle.Sedan : CarBodyStyle.Coupe;
        return new CarProfile(brand, name, style, paint, "AI opponent");
    }
}
