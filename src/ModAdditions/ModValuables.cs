using UnityEngine;

namespace Cerveza_Cristal;

public static class ModValuables
{
    public static readonly ValuableAddition BOTTLE =
    new ValuableAddition(assetName: "bottle_prefab", name: "Cerveza Cristal Bottle", logger: ModEntry.Instance.Logger, valuableData: new ValuableAddition.Data
    (
        value: (1000, 3000),
        mass: 0.5f,
        ValuableVolume.Type.Small,
        durability: 5.0f,
        fragility: 80.0f,
        particleGradient: new Gradient()
        {
            colorKeys = [
                new GradientColorKey(new Color(85 / 255.0f, 39 / 255.0f, 29 / 255.0f), 0.0f),
                new GradientColorKey(new Color(108 / 255.0f, 61 / 255.0f, 51 / 255.0f), 0.0f)
            ],
            alphaKeys = [new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(1.0f, 1.0f)]
        }
    ), additionalComponents: [typeof(JingleBehaviour)]);

    public static ValuableAddition[] ValuableAdditions { get; private set; } = { BOTTLE };
}