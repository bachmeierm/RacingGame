using System.Numerics;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.Simulation.Roads;

namespace RacingGame.Tests.Game;

public sealed class CountryLaneMeshesTests
{
    private static readonly Road Road = new(RacingGame.Track.CreateCanyon().Files.Load().Points);
    private static readonly StreetMesh[] Meshes = [.. CountryLaneMeshes.Create(Road)];

    [Test]
    public void TheAsphaltFacesUpwardsAndHasNoGaps()
    {
        var area = 0.0;

        foreach (var mesh in Meshes)
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var (a, b, c) = (Get(i), Get(i + 1), Get(i + 2));
                var normal = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
                Assert.That(Vector3.Dot(normal, a.Normal), Is.GreaterThanOrEqualTo(0f));
                area += a.Material == StreetMaterial.CountryHatching ? 0.0 : normal.Length() / 2.0;
            }

            StreetVertex Get(int index) => mesh.Vertices[mesh.Indices[index]];
        }

        var lanes = Road.Samples.ToArray().Sum(sample => (double)sample.Width) / Road.Samples.Length * Road.Length;
        Assert.That(area, Is.InRange(lanes * 0.98, lanes * 1.3));

        // It reaches from the first to the last cross-section.
        Assert.That(Meshes[0].Origin, Is.EqualTo(Road.Samples[0].Center));
        Assert.That(
            Meshes[^1].Vertices.Min(vertex => MathF.Abs(
                (Meshes[^1].Origin + vertex.Position - Road.Samples[^1].Center).Length() - Road.Samples[^1].Width / 2f)),
            Is.LessThan(0.1f));
    }

    [Test]
    public void HatchingCoversExactlyTheHatchedShoulders()
    {
        var expected = 0;

        for (var i = 0; i < Road.Samples.Length - 1; i++)
        {
            foreach (var isLeft in (bool[])[true, false])
            {
                if (Road.Samples[i].GetSide(isLeft).Shoulder == RoadShoulder.Hatched &&
                    RoadProfile.HasShoulder(Road.Samples[i], Road.Samples[i + 1], isLeft))
                {
                    expected++;
                }
            }
        }

        Assert.That(expected, Is.Positive);
        Assert.That(
            Meshes.Sum(mesh => mesh.Vertices.Count(vertex => vertex.Material == StreetMaterial.CountryHatching)),
            Is.EqualTo(expected * 4));
    }

    [TestCase(1000f, false)]
    [TestCase(300f, false)]
    [TestCase(80f, true)]
    public void OvertakingIsOnlyForbiddenInCurves(float radius, bool isForbidden)
    {
        var samples = new RoadSample[200];

        for (var i = 0; i < samples.Length; i++)
        {
            var (sine, cosine) = MathF.SinCos(i / radius);
            samples[i] = new RoadSample { Forward = new Vector3(sine, 0f, -cosine), Distance = i };
        }

        foreach (var index in (int[])[0, 100, 199])
        {
            Assert.That(CountryLaneMeshes.IsOvertakingForbidden(samples, index), Is.EqualTo(isForbidden));
        }
    }
}
