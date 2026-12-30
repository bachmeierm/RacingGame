using System.Numerics;

namespace RacingGame.Cars;

/// <summary>Calculates what lies below the hood of the player.</summary>
internal static class EngineShape
{
    /// <param name="isTuned">Whether the engine is more than the one from the factory.</param>
    public static CarShape CreateEngine(bool isTuned)
    {
        var builder = new CarShapeBuilder();
        var covers = isTuned ? CarMaterial.Red : CarMaterial.Plastic;
        var pipes = isTuned ? CarMaterial.Chrome : CarMaterial.Disc;

        AddBox(builder, new Vector3(0f, 0.1f, -1.2f), new Vector3(0.2f, 0.055f, 0.27f), CarMaterial.Disc);
        builder.AddMirroredBox(new Vector3(0.135f, 0.17f, -1.2f), new Vector3(0.055f, 0.02f, 0.25f), yaw: 0f, covers);
        builder.AddEllipsoid(new Vector3(0f, 0.185f, -1.2f), new Vector3(0.05f, 0.035f, 0.25f), pipes);

        // The intake runners between the plenum and both rows of cylinders.
        for (var i = 0; i < 4; i++)
        {
            AddBox(
                builder, new Vector3(0f, 0.178f, -1.38f + i * 0.12f), new Vector3(0.1f, 0.012f, 0.022f), pipes);
        }

        // Radiator, battery, a tank and the strut between the suspension towers.
        AddBox(builder, new Vector3(0f, 0.1f, -1.7f), new Vector3(0.44f, 0.05f, 0.03f), CarMaterial.Disc);
        AddBox(builder, new Vector3(0f, 0.152f, -1.7f), new Vector3(0.44f, 0.006f, 0.035f), CarMaterial.Plastic);
        AddBox(builder, new Vector3(0.44f, 0.12f, -1.03f), new Vector3(0.1f, 0.055f, 0.075f), CarMaterial.Plastic);
        AddBox(builder, new Vector3(0.44f, 0.177f, -1.03f), new Vector3(0.09f, 0.004f, 0.065f), CarMaterial.Red);
        AddBox(builder, new Vector3(-0.46f, 0.11f, -1.02f), new Vector3(0.08f, 0.05f, 0.06f), CarMaterial.Plate);
        AddBox(builder, new Vector3(0f, 0.225f, -0.97f), new Vector3(0.6f, 0.009f, 0.014f), covers);

        if (isTuned)
        {
            // An open air filter.
            builder.AddTurned(
                new Vector3(-0.43f, 0.14f, -1.42f),
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI),
                [
                    (0f, 0.075f, CarMaterial.Chrome), (0.02f, 0.075f, CarMaterial.Red),
                    (0.13f, 0.045f, CarMaterial.Chrome), (0.14f, 0f, CarMaterial.Chrome)
                ]);
        }

        return builder.Build();
    }

    /// <summary>The turbo with the pipe that leads its air to the engine.</summary>
    public static CarShape CreateTurbo()
    {
        var builder = new CarShapeBuilder();
        var center = new Vector3(0.42f, 0.14f, -1.38f);
        builder.AddRing(center, Quaternion.Identity, radius: 0.052f, thickness: 0.032f, CarMaterial.Chrome);
        builder.AddTurned(
            center,
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI),
            [
                (0f, 0.05f, CarMaterial.Chrome), (0.055f, 0.045f, CarMaterial.Chrome),
                (0.055f, 0.036f, CarMaterial.Shadow), (0.03f, 0f, CarMaterial.Shadow)
            ]);
        builder.AddTurned(
            center + new Vector3(-0.02f, 0.05f, 0.02f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.PI / 2f),
            [(0f, 0.026f, CarMaterial.Chrome), (0.38f, 0.026f, CarMaterial.Chrome), (0.38f, 0f, CarMaterial.Chrome)],
            segmentCount: 12);
        AddBox(builder, center + new Vector3(0f, 0f, 0.1f), new Vector3(0.045f, 0.045f, 0.05f), CarMaterial.Gold);

        return builder.Build();
    }

    private static void AddBox(CarShapeBuilder builder, Vector3 center, Vector3 halfSize, CarMaterial material) =>
        builder.AddBox(center, halfSize, Quaternion.Identity, material);
}
