#ifndef SWARM_VOLUME_INCLUDED
#define SWARM_VOLUME_INCLUDED

float3 volume_to_local(float3 world_pos)
{
    return inverse_rotate_by_quaternion(world_pos - _BoundsCenter, _VolumeRotation);
}

float3 volume_to_world_vector(float3 local_vector)
{
    return rotate_by_quaternion(local_vector, _VolumeRotation);
}

float volume_sign(float v)
{
    return v < 0.0 ? -1.0 : 1.0;
}

void volume_boundary(float3 world_pos, out float clearance, out float3 inward)
{
    clearance = -1000000.0;
    inward = float3(0.0, 1.0, 0.0);

    float3 p = volume_to_local(world_pos);
    float3 local_inward = float3(0.0, 1.0, 0.0);
    const float eps = 0.000001;

    if (_VolumeShape == 1) // Sphere
    {
        float dst = length(p);
        clearance = _VolumeRadius - dst;
        local_inward = dst > eps ? -p / dst : float3(0.0, 1.0, 0.0);
    }
    else if (_VolumeShape == 2) // Capsule, local Y axis
    {
        float segment_half = max(0.0, _VolumeHeight * 0.5 - _VolumeRadius);
        float3 closest_axis = float3(0.0, clamp(p.y, -segment_half, segment_half), 0.0);
        float3 delta = p - closest_axis;
        float dst = length(delta);
        clearance = _VolumeRadius - dst;
        local_inward = dst > eps ? -delta / dst : float3(1.0, 0.0, 0.0);
    }
    else if (_VolumeShape == 3) // Cylinder, local Y axis
    {
        float half_height = _VolumeHeight * 0.5;
        float radial = length(p.xz);
        float radial_clearance = _VolumeRadius - radial;
        float axial_clearance = half_height - abs(p.y);

        if (radial_clearance < 0.0 || axial_clearance < 0.0)
        {
            float3 inside = p;

            if (radial > _VolumeRadius && radial > eps)
                inside.xz *= _VolumeRadius / radial;

            inside.y = clamp(inside.y, -half_height, half_height);
            float3 to_inside = inside - p;
            float dst_outside = length(to_inside);
            clearance = -dst_outside;
            local_inward = dst_outside > eps ? to_inside / dst_outside : float3(0.0, -volume_sign(p.y), 0.0);
        }
        else if (radial_clearance < axial_clearance)
        {
            clearance = radial_clearance;
            local_inward = radial > eps ? float3(-p.x / radial, 0.0, -p.z / radial) : float3(1.0, 0.0, 0.0);
        }
        else
        {
            clearance = axial_clearance;
            local_inward = float3(0.0, -volume_sign(p.y), 0.0);
        }
    }
    else // Box, including optional rotation
    {
        float3 abs_p = abs(p);
        float3 delta = clamp(p, -_BoundsExtents, _BoundsExtents) - p;
        float dst_outside = length(delta);

        if (dst_outside > eps)
        {
            clearance = -dst_outside;
            local_inward = delta / dst_outside;
        }
        else
        {
            float3 gaps = _BoundsExtents - abs_p;
            if (gaps.x <= gaps.y && gaps.x <= gaps.z)
            {
                clearance = gaps.x;
                local_inward = float3(-volume_sign(p.x), 0.0, 0.0);
            }
            else if (gaps.y <= gaps.z)
            {
                clearance = gaps.y;
                local_inward = float3(0.0, -volume_sign(p.y), 0.0);
            }
            else
            {
                clearance = gaps.z;
                local_inward = float3(0.0, 0.0, -volume_sign(p.z));
            }
        }
    }

    inward = volume_to_world_vector(local_inward);
}

void get_volume_steering(float3 pos, float3 vel, out float3 acc, out float inf)
{
    float clearance = -1000000.0;
    float3 inward = float3(0.0, 1.0, 0.0);
    volume_boundary(pos + vel * _BoundsLookAhead, clearance, inward);

    float safe_margin = max(_BoundsMargin, 0.0);

    if (_VolumeShape == 0)
        safe_margin = min(safe_margin, min(_BoundsExtents.x, min(_BoundsExtents.y, _BoundsExtents.z)) * 0.9);
    else if (_VolumeShape == 1 || _VolumeShape == 2 || _VolumeShape == 3)
        safe_margin = min(safe_margin, _VolumeRadius * 0.9);

    inf = saturate((safe_margin - clearance) / max(safe_margin, 0.0001));
    inf *= inf;
    acc = limit_magnitude(inward * (inf * _BoundsMaxForce * _BoundsWeight), _BoundsMaxForce);

    if (_VolumeAllowExit != 0)
    {
        float actual_clearance = -1000000.0;
        float3 recovery_inward = float3(0.0, 1.0, 0.0);
        volume_boundary(pos, actual_clearance, recovery_inward);
        float outside = max(-actual_clearance, 0.0);

        if (outside > 0.0)
        {
            float scale = 1.0 + _VolumeReturnGrowth * outside / max(_BoundsMargin, 0.5);
            float recover_force = min(_BoundsMaxForce * 8.0, _BoundsMaxForce * max(1.0, _BoundsWeight) * scale);
            acc = recovery_inward * recover_force;
            inf = 1.0;
        }
    }
}

void volume_filter_external_forces(float3 pos, inout float3 motion_acc)
{
    if (_VolumeAllowExit == 0)
        return;

    float clearance = -1000000.0;
    float3 inward = float3(0.0, 1.0, 0.0);

    volume_boundary(pos, clearance, inward);

    if (clearance >= 0.0)
        return;

    float outside = -clearance;
    float reduction = saturate(outside / max(_BoundsMargin, 0.25));
    float outward_component = max(-dot(motion_acc, inward), 0.0);
    motion_acc += inward * (outward_component * reduction);
}

void enforce_volume_boundary(inout float3 pos, inout float3 vel)
{
    if (_VolumeAllowExit != 0)
        return;

    const float safety = 0.001;
    float3 p = volume_to_local(pos);
    float3 v = inverse_rotate_by_quaternion(vel, _VolumeRotation);

    if (_VolumeShape == 1) // Sphere
    {
        float allowed = max(0.001, _VolumeRadius - safety);
        float dst = length(p);

        if (dst > allowed)
        {
            float3 outward = p / max(dst, 0.000001);
            p = outward * allowed;
            v -= outward * max(dot(v, outward), 0.0);
        }
    }
    else if (_VolumeShape == 2) // Capsule
    {
        float segment_half = max(0.0, _VolumeHeight * 0.5 - _VolumeRadius);
        float3 axis_pos = float3(0.0, clamp(p.y, -segment_half, segment_half), 0.0);
        float3 diff = p - axis_pos;
        float dst = length(diff);
        float allowed = max(0.001, _VolumeRadius - safety);

        if (dst > allowed)
        {
            float3 outward = diff / max(dst, 0.000001);
            p = axis_pos + outward * allowed;
            v -= outward * max(dot(v, outward), 0.0);
        }
    }
    else if (_VolumeShape == 3) // Cylinder
    {
        float allowed_radius = max(0.001, _VolumeRadius - safety);
        float radial = length(p.xz);

        if (radial > allowed_radius)
        {
            float2 outward = p.xz / max(radial, 0.000001);
            p.xz = outward * allowed_radius;
            v.xz -= outward * max(dot(v.xz, outward), 0.0);
        }

        float allowed_half = max(0.001, _VolumeHeight * 0.5 - safety);

        if (p.y < -allowed_half)
        {
            p.y = -allowed_half;
            v.y = max(v.y, 0.0);
        }
        else if (p.y > allowed_half)
        {
            p.y = allowed_half;
            v.y = min(v.y, 0.0);
        }
    }
    else // Oriented Box
    {
        float3 allowed = max(_BoundsExtents - float3(safety, safety, safety), float3(0.001, 0.001, 0.001));

        if (p.x < -allowed.x)
        {
            p.x = -allowed.x;
            v.x = max(v.x, 0.0);
        }
        else if (p.x > allowed.x)
        {
            p.x = allowed.x;
            v.x = min(v.x, 0.0);
        }

        if (p.y < -allowed.y)
        {
            p.y = -allowed.y;
            v.y = max(v.y, 0.0);
        }
        else if (p.y > allowed.y)
        {
            p.y = allowed.y;
            v.y = min(v.y, 0.0);
        }

        if (p.z < -allowed.z)
        {
            p.z = -allowed.z;
            v.z = max(v.z, 0.0);
        }
        else if (p.z > allowed.z)
        {
            p.z = allowed.z;
            v.z = min(v.z, 0.0);
        }
    }

    pos = _BoundsCenter + volume_to_world_vector(p);
    vel = volume_to_world_vector(v);
}
#endif
