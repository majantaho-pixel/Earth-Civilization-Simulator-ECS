using UnityEngine;

namespace ECS.Planet
{
    /// <summary>
    /// Deterministic first-pass climate/biome classifier. Inputs are normalized values in [0,1].
    /// This is a gameplay approximation, not a physically validated climate model.
    /// </summary>
    public static class PlanetBiomeClassifier
    {
        public static BiomeType Classify(float latitude01, float elevation01, float moisture01, float temperature01)
        {
            float latitude = Mathf.Clamp01(latitude01);
            float elevation = Mathf.Clamp01(elevation01);
            float moisture = Mathf.Clamp01(moisture01);
            float temperature = Mathf.Clamp01(temperature01);

            if (elevation < 0.46f) return BiomeType.Ocean;
            if (elevation > 0.91f) return temperature < 0.45f ? BiomeType.Ice : BiomeType.Mountain;
            if (temperature < 0.16f) return BiomeType.Ice;
            if (temperature < 0.28f) return moisture > 0.48f ? BiomeType.Tundra : BiomeType.BorealForest;
            if (temperature > 0.72f)
            {
                if (moisture > 0.68f) return BiomeType.TropicalForest;
                if (moisture > 0.36f) return BiomeType.Savanna;
                return BiomeType.Desert;
            }

            if (moisture < 0.2f) return BiomeType.Desert;
            if (moisture < 0.38f) return BiomeType.Grassland;
            if (moisture > 0.82f) return BiomeType.Wetland;

            // Higher latitudes favour coniferous forest; lower latitudes favour broadleaf forest.
            return latitude > 0.72f ? BiomeType.BorealForest : BiomeType.TemperateForest;
        }

        public static Color GetRepresentativeColor(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.Ocean: return new Color(0.035f, 0.16f, 0.27f);
                case BiomeType.Ice: return new Color(0.88f, 0.93f, 0.96f);
                case BiomeType.Tundra: return new Color(0.48f, 0.53f, 0.43f);
                case BiomeType.BorealForest: return new Color(0.12f, 0.28f, 0.18f);
                case BiomeType.TemperateForest: return new Color(0.12f, 0.38f, 0.2f);
                case BiomeType.Grassland: return new Color(0.48f, 0.55f, 0.22f);
                case BiomeType.Desert: return new Color(0.72f, 0.57f, 0.34f);
                case BiomeType.TropicalForest: return new Color(0.04f, 0.3f, 0.13f);
                case BiomeType.Savanna: return new Color(0.62f, 0.56f, 0.25f);
                case BiomeType.Wetland: return new Color(0.23f, 0.4f, 0.28f);
                case BiomeType.Mountain: return new Color(0.42f, 0.43f, 0.42f);
                default: return Color.magenta;
            }
        }
    }
}