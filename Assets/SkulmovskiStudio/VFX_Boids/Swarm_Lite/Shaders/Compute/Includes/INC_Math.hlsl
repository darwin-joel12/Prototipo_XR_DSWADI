float3 limit_magnitude(float3 value, float max_mag)
{
    float length_sq = dot(value, value);

    if (length_sq > max_mag * max_mag)
        return value * rsqrt(length_sq) * max_mag;

    return value;
}

float hash01(uint x)
{
    x ^= 2747636419u;
    x *= 2654435769u;
    x ^= x >> 16;
    x *= 2654435769u;
    x ^= x >> 16;
    x *= 2654435769u;

    return (x & 0x00FFFFFF) / 16777215.0;
}

float3 rotate_by_quaternion(float3 value, float4 rotation)
{
    return value + 2.0 * cross(rotation.xyz, cross(rotation.xyz, value) + rotation.w * value);
}

float3 inverse_rotate_by_quaternion(float3 value, float4 rotation)
{
    rotation.xyz = -rotation.xyz;
    return rotate_by_quaternion(value, rotation);
}

float3 rotate_towards(float3 from_dir, float3 to_dir, float max_ang)
{
    from_dir = normalize(from_dir);
    to_dir = normalize(to_dir);

    float cosine = clamp(dot(from_dir, to_dir), -1.0, 1.0);
    float3 axis_cross = cross(from_dir, to_dir);
    float sine = length(axis_cross);
    float ang = atan2(sine, cosine);

    if (ang <= max_ang || ang < 0.000001)
        return to_dir;

    if (sine < 0.000001)
        return from_dir;

    float3 axis = axis_cross / sine;
    float stp = min(ang, max_ang);
    float cos_stp = cos(stp);
    float sin_stp = sin(stp);

    return normalize(
        from_dir * cos_stp + cross(axis, from_dir) * sin_stp + axis * dot(axis, from_dir) * (1.0 - cos_stp));
}
