#pragma once

// The share of the pixel that lies between two values. Fades instead of flickering when it is thinner than a pixel.
float GetBand(float value, float from, float to, float footprint)
{
    float halfFootprint = footprint / 2;
    return saturate((min(value + halfFootprint, to) - max(value - halfFootprint, from)) / footprint);
}

// The same for a band that repeats.
float GetBands(float value, float from, float to, float period, float footprint)
{
    float center = (from + to) / 2;
    float nearest = value - period * round((value - center) / period);
    float average = (to - from) / period;

    return lerp(GetBand(nearest, from, to, footprint), average, saturate(footprint / period * 2 - 1));
}
