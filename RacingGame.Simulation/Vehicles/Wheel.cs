using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>A wheel without mass that hangs on a spring and finds the surface with a ray.</summary>
internal struct Wheel
{
    /// <summary>The upper end of the spring relative to the center of mass, in the space of the vehicle.</summary>
    public Vector3 Mount { get; set; }

    public required bool IsFront { get; init; }

    public required bool IsRight { get; init; }

    public bool IsGrounded { get; set; }

    /// <summary>The surface below the mount. Only valid while the wheel is grounded.</summary>
    public RayHit Ground { get; set; }

    /// <summary>How far the wheel has moved across a steep surface that may be an edge, in meters.</summary>
    public float EdgeDistance { get; set; }

    /// <summary>The distance from the mount to the center of the wheel.</summary>
    public float SuspensionLength { get; set; }

    /// <summary>The value of <see cref="SuspensionLength"/> before the last step.</summary>
    public float PreviousSuspensionLength { get; set; }

    /// <summary>The force between the wheel and the surface in N.</summary>
    public float Load { get; set; }

    /// <summary>How fast the tire slides over the surface in m/s.</summary>
    public float SlipSpeed { get; set; }

    /// <summary>The speed of the rolling wheel in rad/s, positive forwards.</summary>
    public float RollSpeed { get; set; }

    /// <summary>The angle of the rolling wheel in radians, positive forwards.</summary>
    public float RollAngle { get; set; }
}
