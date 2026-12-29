namespace RacingGame.Rendering;

/// <summary>What a part of a building consists of.</summary>
/// <remarks>Must match Building.hlsl.</remarks>
public enum BuildingSurface : uint
{
    /// <summary>Concrete, plaster or metal without windows.</summary>
    Plain,

    /// <summary>A glass facade with shops in the ground floor.</summary>
    TowerFacade,

    /// <summary>Single windows with shutters.</summary>
    HouseFacade,

    /// <summary>Wide windows behind balconies.</summary>
    HotelFacade,

    /// <summary>Corrugated metal with large gates.</summary>
    HallFacade,

    /// <summary>Corrugated metal in single boxes.</summary>
    Container,

    /// <summary>Few large windows.</summary>
    VillaFacade,

    /// <summary>A tiled roof.</summary>
    Tiles,

    /// <summary>A shining sign with glyphs along its longer side.</summary>
    Sign,

    /// <summary>The struts of a mast.</summary>
    Lattice,

    /// <summary>A tube or a band that shines everywhere.</summary>
    Glow,

    /// <summary>The upper floors of a house above shops in Chinatown.</summary>
    ShopHouseFacade,

    /// <summary>Bricks with tall windows.</summary>
    CollegeFacade,

    /// <summary>Paper with a light behind it.</summary>
    Paper,

    /// <summary>A shining sign with ornaments along its longer side.</summary>
    OrnamentSign
}
