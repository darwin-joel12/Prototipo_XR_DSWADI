uint obs_type(ObstacleData obs)
{
    return (uint)(obs.position_type.w + 0.5);
}

float3 obs_center(ObstacleData obs)
{
    return obs.position_type.xyz;
}

float obs_clearance(ObstacleData obs, float agent_radius)
{
    return agent_radius + max(obs.wall_settings.y, 0.0);
}

uint box_open_mask(ObstacleData obs)
{
    return (uint)(obs.wall_settings.x + 0.5);
}

bool box_has_open_axes(ObstacleData obs)
{
    return obs_type(obs) == 0u && box_open_mask(obs) != 0u;
}

bool cylinder_has_open_ends(ObstacleData obs)
{
    return obs_type(obs) == 3u && obs.wall_settings.x > 0.5;
}

float coord_component(float3 v, int axis)
{
    return axis == 0 ? v.x : (axis == 1 ? v.y : v.z);
}

float3 axis_normal(int axis, float sign_value)
{
    return axis == 0
               ? float3(sign_value, 0.0, 0.0)
               : (axis == 1 ? float3(0.0, sign_value, 0.0) : float3(0.0, 0.0, sign_value));
}

bool ray_box_axis(float orig, float dir, float ext, float3 neg_n, float3 pos_n, inout float enter_dst,
                  inout float exit_dst, inout float3 hit_n)
{
    const float eps = 0.000001;

    if (abs(dir) < eps)
        return abs(orig) <= ext;

    float t1 = (-ext - orig) / dir;
    float t2 = (ext - orig) / dir;
    float3 n1 = neg_n;
    float3 n2 = pos_n;

    if (t1 > t2)
    {
        float temp_t = t1;
        t1 = t2;
        t2 = temp_t;

        float3 temp_n = n1;
        n1 = n2;
        n2 = temp_n;
    }

    if (t1 > enter_dst)
    {
        enter_dst = t1;
        hit_n = n1;
    }

    exit_dst = min(exit_dst, t2);

    return enter_dst <= exit_dst;
}

bool ray_box_local(float3 ray_orig, float3 ray_dir, float3 ext, float max_dst, out float hit_dst, out float3 hit_n)
{
    float enter_dst = 0.0;
    float exit_dst = max_dst;
    hit_n = 0.0;
    float3 neg_x = float3(-1.0, 0.0, 0.0);
    float3 pos_x = float3(1.0, 0.0, 0.0);

    if (!ray_box_axis(ray_orig.x, ray_dir.x, ext.x, neg_x, pos_x, enter_dst, exit_dst, hit_n))
    {
        hit_dst = max_dst;
        return false;
    }

    float3 neg_y = float3(0.0, -1.0, 0.0);
    float3 pos_y = float3(0.0, 1.0, 0.0);

    if (!ray_box_axis(ray_orig.y, ray_dir.y, ext.y, neg_y, pos_y, enter_dst, exit_dst, hit_n))
    {
        hit_dst = max_dst;
        return false;
    }

    float3 neg_z = float3(0.0, 0.0, -1.0);
    float3 pos_z = float3(0.0, 0.0, 1.0);

    if (!ray_box_axis(ray_orig.z, ray_dir.z, ext.z, neg_z, pos_z, enter_dst, exit_dst, hit_n))
    {
        hit_dst = max_dst;
        return false;
    }

    if (exit_dst < 0.0 || enter_dst > max_dst)
    {
        hit_dst = max_dst;
        hit_n = 0.0;
        return false;
    }

    hit_dst = max(enter_dst, 0.0);
    return true;
}

bool ray_sphere(float3 ray_orig, float3 ray_dir, float3 cent, float r, float max_dst, out float hit_dst,
                out float3 hit_n)
{
    float3 off = ray_orig - cent;
    float b = dot(off, ray_dir);
    float c = dot(off, off) - r * r;
    float h = b * b - c;

    if (h < 0.0)
    {
        hit_dst = max_dst;
        hit_n = 0.0;
        return false;
    }

    float root = sqrt(h);
    float t = -b - root;

    if (t < 0.0)
        t = -b + root;

    if (t < 0.0 || t > max_dst)
    {
        hit_dst = max_dst;
        hit_n = 0.0;
        return false;
    }

    float3 hit_pos = ray_orig + ray_dir * t;
    float3 n = hit_pos - cent;

    hit_dst = t;
    hit_n = dot(n, n) > 0.000001 ? normalize(n) : float3(1.0, 0.0, 0.0);

    return true;
}

bool ray_capsule_local(float3 ray_orig, float3 ray_dir, float r, float half_seg, float max_dst, out float hit_dst,
                       out float3 hit_n)
{
    if (half_seg <= 0.000001)
        return ray_sphere(ray_orig, ray_dir, 0.0, r, max_dst, hit_dst, hit_n);

    float3 p_a = float3(0.0, -half_seg, 0.0);
    float3 p_b = float3(0.0, half_seg, 0.0);
    float3 ba = p_b - p_a;
    float3 oa = ray_orig - p_a;

    float baba = dot(ba, ba);
    float bard = dot(ba, ray_dir);
    float baoa = dot(ba, oa);
    float rdoa = dot(ray_dir, oa);
    float oaoa = dot(oa, oa);

    float a = baba - bard * bard;
    float b = baba * rdoa - baoa * bard;
    float c = baba * oaoa - baoa * baoa - r * r * baba;

    bool found = false;
    float best_dst = max_dst;
    float3 best_n = 0.0;

    if (abs(a) > 0.000001)
    {
        float h = b * b - a * c;

        if (h >= 0.0)
        {
            float t = (-b - sqrt(h)) / a;
            float y = baoa + t * bard;

            if (t >= 0.0 && t <= max_dst && y > 0.0 && y < baba)
            {
                float3 hit_pos = ray_orig + ray_dir * t;
                float seg_y = clamp(hit_pos.y, -half_seg, half_seg);
                float3 closest = float3(0.0, seg_y, 0.0);
                float3 n = hit_pos - closest;

                found = true;
                best_dst = t;
                best_n = normalize(n);
            }
        }
    }

    float cap_dst;
    float3 cap_n;

    if (ray_sphere(ray_orig, ray_dir, p_a, r, max_dst, cap_dst, cap_n) && cap_dst < best_dst)
    {
        found = true;
        best_dst = cap_dst;
        best_n = cap_n;
    }

    if (ray_sphere(ray_orig, ray_dir, p_b, r, max_dst, cap_dst, cap_n) && cap_dst < best_dst)
    {
        found = true;
        best_dst = cap_dst;
        best_n = cap_n;
    }

    hit_dst = best_dst;
    hit_n = best_n;
    return found;
}

bool point_near_box_walls(float3 pos, float3 ext, uint open_mask, float clearance)
{
    if ((open_mask & 1u) == 0u &&
        abs(abs(pos.x) - ext.x) <= clearance &&
        abs(pos.y) <= ext.y + clearance &&
        abs(pos.z) <= ext.z + clearance)
        return true;

    if ((open_mask & 2u) == 0u &&
        abs(abs(pos.y) - ext.y) <= clearance &&
        abs(pos.x) <= ext.x + clearance &&
        abs(pos.z) <= ext.z + clearance)
        return true;

    if ((open_mask & 4u) == 0u &&
        abs(abs(pos.z) - ext.z) <= clearance &&
        abs(pos.x) <= ext.x + clearance &&
        abs(pos.y) <= ext.y + clearance)
        return true;

    return false;
}

bool ray_box_walls_local(float3 orig, float3 dir, float3 ext, uint open_mask,
                         float clearance, float max_dst, out float hit_dst, out float3 hit_n)
{
    bool found = false;
    hit_dst = max_dst;
    hit_n = 0.0;

    [unroll]
    for (int axis = 0; axis < 3; axis++)
    {
        if ((open_mask & (1u << axis)) != 0u)
            continue;

        float start_coord = coord_component(orig, axis);
        float dir_coord = coord_component(dir, axis);

        [unroll]
        for (int side_index = 0; side_index < 2; side_index++)
        {
            float wall = (side_index == 0 ? -1.0 : 1.0) * coord_component(ext, axis);
            float rel = start_coord - wall;
            float side = rel >= 0.0 ? 1.0 : -1.0;

            if (dir_coord * side >= -0.0000001)
                continue;

            float t = (wall + side * clearance - start_coord) / dir_coord;

            if (abs(rel) <= clearance)
                t = 0.0;

            if (t < -0.000001 || t > hit_dst)
                continue;

            float3 hit = orig + dir * max(t, 0.0);
            bool within_face = true;

            [unroll]
            for (int other = 0; other < 3; other++)
            {
                if (other != axis && abs(coord_component(hit, other)) > coord_component(ext, other) + clearance)
                    within_face = false;
            }

            if (!within_face)
                continue;

            hit_dst = max(0.0, t);
            hit_n = axis_normal(axis, side);
            found = true;
        }
    }
    return found;
}

bool project_box_walls_local(inout float3 pos, float3 ext, uint open_mask,
                             float clearance, out float3 normal)
{
    normal = 0.0;
    float best = clearance + 0.000001;
    float3 target_pos = pos;

    [unroll]
    for (int axis = 0; axis < 3; axis++)
    {
        if ((open_mask & (1u << axis)) != 0u)
            continue;

        float value = coord_component(pos, axis);
        float face_sign = value >= 0.0 ? 1.0 : -1.0;
        float wall = face_sign * coord_component(ext, axis);
        float side = (value - wall) >= 0.0 ? 1.0 : -1.0;
        float gap = abs(value - wall);

        if (gap > clearance || gap >= best)
            continue;

        bool in_face = true;

        [unroll]
        for (int other = 0; other < 3; other++)
        {
            if (other != axis && abs(coord_component(pos, other)) > coord_component(ext, other) + clearance)
                in_face = false;
        }

        if (!in_face)
            continue;

        best = gap;
        normal = axis_normal(axis, side);
        target_pos = pos + normal * (clearance - gap + 0.002);
    }

    if (dot(normal, normal) < 0.5)
        return false;

    pos = target_pos;
    return true;
}

bool ray_cylinder_wall_local(float3 orig, float3 dir, float r, float half_h,
                             float clearance, float max_dst, out float hit_dst, out float3 hit_n)
{
    hit_dst = max_dst;
    hit_n = 0.0;

    float radial = length(orig.xz);
    bool from_inside = radial <= r;
    float hit_radius = from_inside ? max(0.0001, r - clearance) : r + clearance;
    float a = dot(dir.xz, dir.xz);

    if (a < 0.0000000001)
        return false;

    float b = dot(orig.xz, dir.xz);
    float c = dot(orig.xz, orig.xz) - hit_radius * hit_radius;
    float discr = b * b - a * c;

    if (discr < 0.0)
        return false;

    float root = sqrt(discr);
    float t = from_inside ? (-b + root) / a : (-b - root) / a;
    float approaching = from_inside ? b : -b;

    if (abs(radial - r) <= clearance && approaching > 0.0000001)
        t = 0.0;

    if (t < -0.000001 || t > max_dst)
        return false;

    t = max(t, 0.0);
    float3 point_at_hit = orig + dir * t;

    if (abs(point_at_hit.y) > half_h + clearance)
        return false;

    float n_len_sq = dot(point_at_hit.xz, point_at_hit.xz);

    if (n_len_sq < 0.00000001)
        return false;

    float3 radial_normal = float3(point_at_hit.x, 0.0, point_at_hit.z) * rsqrt(n_len_sq);
    hit_n = from_inside ? -radial_normal : radial_normal;
    hit_dst = t;
    return true;
}

bool project_cylinder_wall_local(inout float3 pos, float r, float half_h, float clearance, out float3 normal)
{
    normal = 0.0;
    float radial = length(pos.xz);

    if (abs(pos.y) > half_h + clearance || abs(radial - r) > clearance)
        return false;

    float side = radial >= r ? 1.0 : -1.0;
    float3 outward = radial > 0.000001 ? float3(pos.x / radial, 0.0, pos.z / radial) : float3(1.0, 0.0, 0.0);
    normal = outward * side;
    float corrected_r = max(0.0, r + side * (clearance + 0.002));
    pos.xz = outward.xz * corrected_r;
    return true;
}

bool ray_closed_cylinder_local(float3 orig, float3 dir, float radius, float half_h,
                               float max_dst, out float hit_dst, out float3 hit_n)
{
    hit_dst = max_dst;
    hit_n = 0.0;
    bool found = false;
    float a = dot(dir.xz, dir.xz);
    float b = dot(orig.xz, dir.xz);
    float c = dot(orig.xz, orig.xz) - radius * radius;
    float discr = b * b - a * c;

    if (a > 0.000000001 && discr >= 0.0)
    {
        float t = (-b - sqrt(discr)) / a;

        if (t >= 0.0 && t <= hit_dst && abs(orig.y + dir.y * t) <= half_h)
        {
            float3 hit = orig + dir * t;
            float r_sq = dot(hit.xz, hit.xz);

            if (r_sq > 0.000000001)
            {
                hit_dst = t;
                hit_n = float3(hit.x, 0.0, hit.z) * rsqrt(r_sq);
                found = true;
            }
        }
    }

    if (abs(dir.y) > 0.0000001)
    {
        [unroll]
        for (int i = 0; i < 2; i++)
        {
            float sign_y = i == 0 ? -1.0 : 1.0;
            float t = (sign_y * half_h - orig.y) / dir.y;

            if (t < 0.0 || t > hit_dst)
                continue;

            float2 cap_pos = orig.xz + dir.xz * t;

            if (dot(cap_pos, cap_pos) > radius * radius)
                continue;

            hit_dst = t;
            hit_n = float3(0.0, sign_y, 0.0);
            found = true;
        }
    }
    return found;
}

bool project_closed_cylinder_local(inout float3 pos, float r, float half_h, out float3 normal)
{
    normal = 0.0;
    float radial = length(pos.xz);

    if (radial > r || abs(pos.y) > half_h)
        return false;

    float side_gap = r - radial;
    float cap_gap = half_h - abs(pos.y);

    if (side_gap <= cap_gap)
    {
        normal = radial > 0.000001 ? float3(pos.x / radial, 0.0, pos.z / radial) : float3(1.0, 0.0, 0.0);
        pos.xz = normal.xz * (r + 0.002);
    }
    else
    {
        normal = float3(0.0, pos.y >= 0.0 ? 1.0 : -1.0, 0.0);
        pos.y = normal.y * (half_h + 0.002);
    }

    return true;
}

bool point_inside_obs(ObstacleData obs, float3 world_pos, float agent_r)
{
    uint type = obs_type(obs);
    float3 center = obs_center(obs);
    agent_r = obs_clearance(obs, agent_r);

    if (type == 1u)
    {
        float r = obs.shape.x + agent_r;
        float3 del = world_pos - center;

        return dot(del, del) <= r * r;
    }

    float3 loc_pos = inverse_rotate_by_quaternion(world_pos - center, obs.rotation);

    if (type == 0u)
    {
        if (box_has_open_axes(obs))
            return point_near_box_walls(loc_pos, obs.shape.xyz, box_open_mask(obs), agent_r);

        float3 ext = obs.shape.xyz + agent_r.xxx;
        return abs(loc_pos.x) <= ext.x && abs(loc_pos.y) <= ext.y && abs(loc_pos.z) <= ext.z;
    }

    if (type == 3u)
    {
        float radial = length(loc_pos.xz);

        if (cylinder_has_open_ends(obs))
            return abs(radial - obs.shape.x) <= agent_r && abs(loc_pos.y) <= obs.shape.y + agent_r;

        return radial <= obs.shape.x + agent_r && abs(loc_pos.y) <= obs.shape.y + agent_r;
    }

    float r = obs.shape.x + agent_r;
    float half_seg = obs.shape.y;
    float y = clamp(loc_pos.y, -half_seg, half_seg);
    float3 del = loc_pos - float3(0.0, y, 0.0);

    return dot(del, del) <= r * r;
}

bool ray_obs(ObstacleData obs, float3 world_orig, float3 world_dir, float max_dst, float agent_r,
             out float hit_dst, out float3 world_hit_n)
{
    uint type = obs_type(obs);
    float3 center = obs_center(obs);
    agent_r = obs_clearance(obs, agent_r);

    if (type == 1u)
        return ray_sphere(world_orig, world_dir, center, obs.shape.x + agent_r, max_dst, hit_dst, world_hit_n);

    float3 loc_orig = inverse_rotate_by_quaternion(world_orig - center, obs.rotation);
    float3 loc_dir = inverse_rotate_by_quaternion(world_dir, obs.rotation);
    float3 loc_n;
    bool hit;

    if (type == 0u)
    {
        if (box_has_open_axes(obs))
            hit = ray_box_walls_local(loc_orig, loc_dir, obs.shape.xyz, box_open_mask(obs),
                                      agent_r, max_dst, hit_dst, loc_n);
        else hit = ray_box_local(loc_orig, loc_dir, obs.shape.xyz + agent_r.xxx, max_dst, hit_dst, loc_n);
    }
    else if (type == 3u)
    {
        if (cylinder_has_open_ends(obs))
            hit = ray_cylinder_wall_local(loc_orig, loc_dir, obs.shape.x, obs.shape.y,
                                          agent_r, max_dst, hit_dst, loc_n);
        else
            hit = ray_closed_cylinder_local(loc_orig, loc_dir, obs.shape.x + agent_r,
                                            obs.shape.y + agent_r, max_dst, hit_dst, loc_n);
    }
    else
    {
        hit = ray_capsule_local(loc_orig, loc_dir, obs.shape.x + agent_r, obs.shape.y, max_dst, hit_dst, loc_n);
    }

    world_hit_n = hit ? normalize(rotate_by_quaternion(loc_n, obs.rotation)) : 0.0;

    return hit;
}

bool obs_broad_phase(ObstacleData obs, float3 world_pos, float max_dst, float agent_r)
{
    float r = obs.shape.w + obs_clearance(obs, agent_r) + max_dst;
    float3 del = obs_center(obs) - world_pos;
    return dot(del, del) <= r * r;
}

float get_min_clearance(float3 world_pos, float3 world_dir, float max_dst)
{
    float best_dst = max_dst;

    for (uint stat_ind = 0; stat_ind < _StaticObstacleCount; stat_ind++)
    {
        ObstacleData obs = _StaticObstacles[stat_ind];

        if (!obs_broad_phase(obs, world_pos, max_dst, _ObstacleAgentRadius))
            continue;

        if (point_inside_obs(obs, world_pos, _ObstacleAgentRadius))
            return 0.0;

        float hit_dst;
        float3 hit_n;

        if (ray_obs(obs, world_pos, world_dir, best_dst, _ObstacleAgentRadius, hit_dst, hit_n))
            best_dst = min(best_dst, hit_dst);
    }

    for (uint dyn_ind = 0; dyn_ind < _DynamicObstacleCount; dyn_ind++)
    {
        ObstacleData obs = _DynamicObstacles[dyn_ind];

        if (!obs_broad_phase(obs, world_pos, max_dst, _ObstacleAgentRadius))
            continue;

        if (point_inside_obs(obs, world_pos, _ObstacleAgentRadius))
            return 0.0;

        float hit_dst;
        float3 hit_n;

        if (ray_obs(obs, world_pos, world_dir, best_dst, _ObstacleAgentRadius, hit_dst, hit_n))
            best_dst = min(best_dst, hit_dst);
    }

    return best_dst;
}

float2 get_probe_ring_dir(int index)
{
    const float diagonal = 0.70710678118;

    if (index == 0) return float2(1.0, 0.0);
    if (index == 1) return float2(diagonal, diagonal);
    if (index == 2) return float2(0.0, 1.0);
    if (index == 3) return float2(-diagonal, diagonal);
    if (index == 4) return float2(-1.0, 0.0);
    if (index == 5) return float2(-diagonal, -diagonal);
    if (index == 6) return float2(0.0, -1.0);

    return float2(diagonal, -diagonal);
}

float get_trajectory_clearance(float3 world_pos, float3 fwd, float3 target_dir, float spd, float detection_dst)
{
    const int trajectory_stp = 6;

    float stp_dst = detection_dst / trajectory_stp;
    float stp_t = stp_dst / max(spd, 0.0001);
    float max_stp_ang = _ObstacleMaxTurnRate * stp_t;
    float3 simulated_pos = world_pos;
    float3 simulated_dir = fwd;
    float travelled = 0.0;

    [loop]
    for (int stp_ind = 0; stp_ind < trajectory_stp; stp_ind++)
    {
        simulated_dir = rotate_towards(simulated_dir, target_dir, max_stp_ang);
        float clearance = get_min_clearance(simulated_pos, simulated_dir, stp_dst);

        if (clearance < stp_dst - 0.0001)
            return travelled + clearance;

        simulated_pos += simulated_dir * stp_dst;
        travelled += stp_dst;
    }

    return detection_dst;
}

float3 choose_avoidance_dir(uint id, float3 world_pos, float3 fwd, float spd, float detect_dst,
                            out float best_clearance)
{
    float3 ref_axis = abs(fwd.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    float3 right = normalize(cross(ref_axis, fwd));
    float3 up = normalize(cross(fwd, right));
    float fwd_weight = cos(_ObstacleProbeAngle);
    float radial_weight = sin(_ObstacleProbeAngle);
    float phase = hash01(id + 71u) * 6.28318530718;
    float phase_cos = cos(phase);
    float phase_sin = sin(phase);
    best_clearance = -1.0;
    float3 best_dir = fwd;

    [loop]
    for (int probe_ind = 0; probe_ind < 8; probe_ind++)
    {
        float2 ring = get_probe_ring_dir(probe_ind);
        float2 rotated_ring = float2(ring.x * phase_cos - ring.y * phase_sin, ring.x * phase_sin + ring.y * phase_cos);
        float3 radial = right * rotated_ring.x + up * rotated_ring.y;
        float3 candidate_direction = normalize(fwd * fwd_weight + radial * radial_weight);

        float clearance = get_trajectory_clearance(world_pos, fwd, candidate_direction, spd, detect_dst);

        if (clearance > best_clearance)
        {
            best_clearance = clearance;
            best_dir = candidate_direction;

            if (clearance >= detect_dst - 0.0001)
                break;
        }
    }

    return best_dir;
}

bool plan_obs_avoidance(uint id, float3 world_pos, float3 vel, float boid_max_spd, out float3 avoid_dir,
                        out float threat, out float spd_lmt)
{
    avoid_dir = 0.0;
    threat = 0.0;
    spd_lmt = length(vel);

    if ((_StaticObstacleCount + _DynamicObstacleCount) == 0u)
        return false;

    float spd = length(vel);

    if (spd < 0.000001)
        return false;

    float3 fwd = vel / spd;
    float turn_r = spd / max(_ObstacleMaxTurnRate, 0.01745329252);
    float turn_arc_dst = turn_r * max(_ObstacleProbeAngle, 0.1745329252);
    float detection_dst = max(_ObstacleDetectionDistance, turn_arc_dst * 1.25);
    float fwd_clearance = get_min_clearance(world_pos, fwd, detection_dst);

    if (fwd_clearance >= detection_dst - 0.0001)
        return false;

    float normalized_threat = 1.0 - saturate(fwd_clearance / max(detection_dst, 0.0001));

    threat = smoothstep(0.0, 1.0, normalized_threat);

    float best_clearance;

    avoid_dir = choose_avoidance_dir(id, world_pos, fwd, spd, detection_dst, best_clearance);

    float turn_angle = acos(clamp(dot(fwd, avoid_dir), -1.0, 1.0));
    float turn_rate = max(_ObstacleMaxTurnRate, 0.01745329252);
    float turn_dst = spd * turn_angle / turn_rate;
    float safe_fwd_dst = max(0.0, fwd_clearance - _ObstacleAgentRadius * 0.25);
    float available_dst = max(0.0, safe_fwd_dst - turn_dst * 0.5);
    float braking_spd = sqrt(max(0.0, 2.0 * max(_MaxForce, 0.01) * available_dst));
    float min_spd = boid_max_spd * _ObstacleMinSpeedFactor;
    float turn_lmt_spd = best_clearance * turn_rate / max(turn_angle, 0.1745329252);
    float preferred_spd = clamp(turn_lmt_spd, min_spd, spd);
    float escape_spd = max(boid_max_spd * max(_ObstacleMinSpeedFactor, 0.05), 0.01);
    spd_lmt = min(spd, max(min(preferred_spd, braking_spd), escape_spd));

    return true;
}

bool obs_segment_is_clear(float3 start_pos, float3 end_pos)
{
    float3 delta = end_pos - start_pos;
    float dst = length(delta);

    if (dst < 0.00001)
        return true;

    return get_min_clearance(start_pos, delta / dst, dst) >= dst - 0.002;
}

bool get_blocking_box(float3 start_pos, float3 goal_pos, out ObstacleData best_obs)
{
    float3 to_goal = goal_pos - start_pos;
    float goal_dst = length(to_goal);
    best_obs.position_type = 0.0;
    best_obs.rotation = 0.0;
    best_obs.shape = 0.0;
    best_obs.wall_settings = 0.0;

    if (goal_dst < 0.3)
        return false;

    float3 goal_dir = to_goal / goal_dst;
    float best_dst = goal_dst;
    bool found = false;

    [loop]
    for (uint static_box_ind = 0; static_box_ind < _StaticObstacleCount; static_box_ind++)
    {
        ObstacleData obs = _StaticObstacles[static_box_ind];

        if (obs_type(obs) != 0u || box_has_open_axes(obs) || !obs_broad_phase(
            obs, start_pos, goal_dst, _ObstacleAgentRadius))
            continue;

        if (point_inside_obs(obs, goal_pos, _ObstacleAgentRadius))
            continue;

        float dst;
        float3 n;

        if (ray_obs(obs, start_pos, goal_dir, best_dst, _ObstacleAgentRadius, dst, n) && dst < best_dst - 0.002)
        {
            best_dst = dst;
            best_obs = obs;
            found = true;
        }
    }

    [loop]
    for (uint dynamic_box_ind = 0; dynamic_box_ind < _DynamicObstacleCount; dynamic_box_ind++)
    {
        ObstacleData obs = _DynamicObstacles[dynamic_box_ind];

        if (obs_type(obs) != 0u || box_has_open_axes(obs) || !obs_broad_phase(
            obs, start_pos, goal_dst, _ObstacleAgentRadius))
            continue;

        if (point_inside_obs(obs, goal_pos, _ObstacleAgentRadius))
            continue;

        float dst;
        float3 n;

        if (ray_obs(obs, start_pos, goal_dir, best_dst, _ObstacleAgentRadius, dst, n) && dst < best_dst - 0.002)
        {
            best_dst = dst;
            best_obs = obs;
            found = true;
        }
    }

    return found;
}

float axis_value(float3 value, int axis)
{
    if (axis == 0) return value.x;
    if (axis == 1) return value.y;
    return value.z;
}

float choose_box_route_side(uint id, ObstacleData obs, float3 world_pos, float3 goal_pos)
{
    float3 local_pos = inverse_rotate_by_quaternion(world_pos - obs_center(obs), obs.rotation);
    float3 local_goal = inverse_rotate_by_quaternion(goal_pos - obs_center(obs), obs.rotation);
    float3 dir = abs(local_goal - local_pos);
    int primary_axis = dir.x >= dir.y && dir.x >= dir.z ? 0 : (dir.y >= dir.z ? 1 : 2);
    float3 ext = obs.shape.xyz + obs_clearance(obs, _ObstacleAgentRadius);
    float best_exit = 1e30;
    int side_axis = 0;

    [unroll]
    for (int axis = 0; axis < 3; axis++)
    {
        if (axis == primary_axis)
            continue;

        float dst_to_edge = axis_value(ext, axis) - abs(axis_value(local_pos, axis));

        if (dst_to_edge < best_exit)
        {
            best_exit = dst_to_edge;
            side_axis = axis;
        }
    }

    float side_val = axis_value(local_pos, side_axis);

    if (abs(side_val) < 0.05)
        side_val = axis_value(local_goal, side_axis);

    if (abs(side_val) < 0.05)
        side_val = hash01(id + 97u) >= 0.5 ? 1.0 : -1.0;

    return (float)(side_axis + 1) * (side_val >= 0.0 ? 1.0 : -1.0);
}

bool choose_box_detour_waypoint(ObstacleData obs, float3 world_pos, float3 goal_pos,
                                float route_side, out float3 waypoint)
{
    float clearance = max(0.18, _ObstacleAgentRadius * 0.5);
    float3 ext = obs.shape.xyz + (obs_clearance(obs, _ObstacleAgentRadius) + clearance);
    float3 center = obs_center(obs);
    float3 local_pos = inverse_rotate_by_quaternion(world_pos - center, obs.rotation);
    float candidate_score = 1e30;
    int side_axis = (int)(abs(route_side) + 0.5) - 1;
    float side_sign = route_side >= 0.0 ? 1.0 : -1.0;
    bool found = false;
    waypoint = 0.0;

    [loop]
    for (int ind = 0; ind < 12; ind++)
    {
        int edge_axis = ind >> 2;
        int sides = ind & 3;
        float sign_a = (sides & 1) != 0 ? 1.0 : -1.0;
        float sign_b = (sides & 2) != 0 ? 1.0 : -1.0;
        float3 local_wp;

        if (edge_axis == 0)
            local_wp = float3(clamp(local_pos.x, -ext.x, ext.x), sign_a * ext.y, sign_b * ext.z);
        else if (edge_axis == 1)
            local_wp = float3(sign_a * ext.x, clamp(local_pos.y, -ext.y, ext.y), sign_b * ext.z);
        else
            local_wp = float3(sign_a * ext.x, sign_b * ext.y, clamp(local_pos.z, -ext.z, ext.z));

        if (abs(axis_value(local_wp, side_axis) - side_sign * axis_value(ext, side_axis)) > 0.0001)
            continue;

        float3 candidate = center + rotate_by_quaternion(local_wp, obs.rotation);
        float candidate_dst = distance(world_pos, candidate);

        if (candidate_dst < 0.08)
            continue;

        if (!obs_segment_is_clear(world_pos, candidate))
            continue;

        float score = candidate_dst + distance(candidate, goal_pos);

        if (!obs_segment_is_clear(candidate, goal_pos))
            score += 1000.0;

        if (score < candidate_score)
        {
            candidate_score = score;
            waypoint = candidate;
            found = true;
        }
    }

    return found;
}

bool box_near_route(float3 world_pos, float max_dst)
{
    float max_dst_sq = max_dst * max_dst;

    [loop]
    for (uint nearby_static_ind = 0; nearby_static_ind < _StaticObstacleCount; nearby_static_ind++)
    {
        ObstacleData obs = _StaticObstacles[nearby_static_ind];

        if (obs_type(obs) != 0u || box_has_open_axes(obs))
            continue;

        float3 loc = inverse_rotate_by_quaternion(world_pos - obs_center(obs), obs.rotation);
        float3 delta = max(abs(loc) - obs.shape.xyz - obs_clearance(obs, _ObstacleAgentRadius), 0.0);

        if (dot(delta, delta) <= max_dst_sq)
            return true;
    }

    [loop]
    for (uint nearby_dynamic_ind = 0; nearby_dynamic_ind < _DynamicObstacleCount; nearby_dynamic_ind++)
    {
        ObstacleData obs = _DynamicObstacles[nearby_dynamic_ind];

        if (obs_type(obs) != 0u || box_has_open_axes(obs))
            continue;

        float3 loc = inverse_rotate_by_quaternion(world_pos - obs_center(obs), obs.rotation);
        float3 delta = max(abs(loc) - obs.shape.xyz - obs_clearance(obs, _ObstacleAgentRadius), 0.0);

        if (dot(delta, delta) <= max_dst_sq)
            return true;
    }

    return false;
}

bool update_box_detour(uint id, float3 boid_pos, float3 goal_pos, float4 prev_route, out float3 next_waypoint,
                       out float next_side)
{
    next_waypoint = 0.0;
    next_side = 0.0;

    if (obs_segment_is_clear(boid_pos, goal_pos))
        return false;

    if (abs(prev_route.w) > 0.5)
    {
        float remain = distance(boid_pos, prev_route.xyz);

        if (remain > 0.08 && obs_segment_is_clear(boid_pos, prev_route.xyz))
        {
            next_waypoint = prev_route.xyz;
            next_side = prev_route.w;
            return true;
        }
    }

    ObstacleData blocking_obs;

    if (!get_blocking_box(boid_pos, goal_pos, blocking_obs))
        return false;

    float side = abs(prev_route.w) > 0.5
                     ? prev_route.w
                     : choose_box_route_side(id, blocking_obs, boid_pos, goal_pos);

    if (choose_box_detour_waypoint(blocking_obs, boid_pos, goal_pos, side, next_waypoint))
    {
        next_side = side;
        return true;
    }

    if (abs(prev_route.w) > 0.5)
    {
        next_waypoint = prev_route.xyz;
        next_side = prev_route.w;
        return true;
    }

    return false;
}

bool project_outside_obs(uint id, ObstacleData obs, inout float3 world_pos, out float3 world_n)
{
    world_n = 0.0;

    uint type = obs_type(obs);
    float3 center = obs_center(obs);
    float agent_r = obs_clearance(obs, _ObstacleAgentRadius);

    if (type == 1u)
    {
        float r = obs.shape.x + agent_r;
        float3 del = world_pos - center;
        float dst_sq = dot(del, del);

        if (dst_sq > r * r)
            return false;

        float3 n;

        if (dst_sq > 0.000001)
        {
            n = del * rsqrt(dst_sq);
        }
        else
        {
            float angle = hash01(id + 191u) * 6.28;
            n = float3(cos(angle), 0.0, sin(angle));
        }

        world_pos = center + n * (r + 0.002);
        world_n = n;

        return true;
    }

    float3 loc_pos = inverse_rotate_by_quaternion(world_pos - center, obs.rotation);

    if (type == 0u)
    {
        if (box_has_open_axes(obs))
        {
            float3 local_n;

            if (!project_box_walls_local(loc_pos, obs.shape.xyz, box_open_mask(obs), agent_r, local_n))
                return false;

            world_pos = center + rotate_by_quaternion(loc_pos, obs.rotation);
            world_n = normalize(rotate_by_quaternion(local_n, obs.rotation));
            return true;
        }

        float3 ext = obs.shape.xyz + agent_r.xxx;

        if (abs(loc_pos.x) > ext.x || abs(loc_pos.y) > ext.y || abs(loc_pos.z) > ext.z)
            return false;

        float3 dst_to_face = ext - abs(loc_pos);
        float3 loc_n = 0.0;

        if (dst_to_face.x <= dst_to_face.y && dst_to_face.x <= dst_to_face.z)
        {
            float side = loc_pos.x >= 0.0 ? 1.0 : -1.0;
            loc_n = float3(side, 0.0, 0.0);
            loc_pos.x = side * (ext.x + 0.002);
        }
        else if (dst_to_face.y <= dst_to_face.z)
        {
            float side = loc_pos.y >= 0.0 ? 1.0 : -1.0;
            loc_n = float3(0.0, side, 0.0);
            loc_pos.y = side * (ext.y + 0.002);
        }
        else
        {
            float side = loc_pos.z >= 0.0 ? 1.0 : -1.0;
            loc_n = float3(0.0, 0.0, side);
            loc_pos.z = side * (ext.z + 0.002);
        }

        world_pos = center + rotate_by_quaternion(loc_pos, obs.rotation);
        world_n = normalize(rotate_by_quaternion(loc_n, obs.rotation));

        return true;
    }

    if (type == 3u)
    {
        float3 local_normal;
        bool projected;

        if (cylinder_has_open_ends(obs))
            projected = project_cylinder_wall_local(loc_pos, obs.shape.x, obs.shape.y,
                                                    agent_r, local_normal);
        else
            projected = project_closed_cylinder_local(loc_pos, obs.shape.x + agent_r,
                                                      obs.shape.y + agent_r, local_normal);
        if (!projected)
            return false;

        world_pos = center + rotate_by_quaternion(loc_pos, obs.rotation);
        world_n = normalize(rotate_by_quaternion(local_normal, obs.rotation));
        return true;
    }

    float r = obs.shape.x + agent_r;
    float half_seg = obs.shape.y;
    float seg_y = clamp(loc_pos.y, -half_seg, half_seg);
    float3 closest = float3(0.0, seg_y, 0.0);
    float3 del = loc_pos - closest;
    float dst_sq = dot(del, del);

    if (dst_sq > r * r)
        return false;

    float3 loc_n;

    if (dst_sq > 0.000001)
    {
        loc_n = del * rsqrt(dst_sq);
    }
    else
    {
        float ang = hash01(id + 223u) * 6.28318530718;
        loc_n = float3(cos(ang), 0.0, sin(ang));
    }

    loc_pos = closest + loc_n * (r + 0.002);
    world_pos = center + rotate_by_quaternion(loc_pos, obs.rotation);
    world_n = normalize(rotate_by_quaternion(loc_n, obs.rotation));

    return true;
}

void resolve_safety_vel(float3 surface_n, float3 pref_dir, inout float3 vel, float boid_max_spd)
{
    float spd = length(vel);

    if (spd < 0.000001)
        spd = max(boid_max_spd * _ObstacleMinSpeedFactor, 0.01);

    float safe_spd = min(spd, max(boid_max_spd * _ObstacleMinSpeedFactor, 0.01));
    float3 safe_dir = vel;
    float inward = dot(safe_dir, surface_n);

    if (inward < 0.0)
        safe_dir -= surface_n * inward;

    if (dot(safe_dir, safe_dir) < 0.000001)
    {
        safe_dir = pref_dir;
        float preferred_inward = dot(safe_dir, surface_n);

        if (preferred_inward < 0.0)
            safe_dir -= surface_n * preferred_inward;
    }

    if (dot(safe_dir, safe_dir) < 0.000001)
    {
        float3 ref_axis = abs(surface_n.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
        safe_dir = cross(surface_n, ref_axis);
    }

    safe_dir = normalize(safe_dir + surface_n * 0.05);

    vel = safe_dir * safe_spd;
}

void project_outside_all_obs(uint id, inout float3 world_pos, inout float3 vel, float3 pref_dir, float boid_max_spd)
{
    [loop]
    for (int pass_ind = 0; pass_ind < 2; pass_ind++)
    {
        for (uint static_ind = 0; static_ind < _StaticObstacleCount; static_ind++)
        {
            float3 surface_n;

            if (project_outside_obs(id, _StaticObstacles[static_ind], world_pos, surface_n))
                resolve_safety_vel(surface_n, pref_dir, vel, boid_max_spd);
        }

        for (uint dyn_ind = 0; dyn_ind < _DynamicObstacleCount; dyn_ind++)
        {
            float3 surface_n;

            if (project_outside_obs(id, _DynamicObstacles[dyn_ind], world_pos, surface_n))
                resolve_safety_vel(surface_n, pref_dir, vel, boid_max_spd);
        }
    }
}

bool find_nearest_swept_hit(float3 world_orig, float3 world_dir, float max_dst, out float hit_dst, out float3 hit_n)
{
    bool found = false;
    hit_dst = max_dst;
    hit_n = 0.0;

    for (uint static_ind = 0; static_ind < _StaticObstacleCount; static_ind++)
    {
        ObstacleData obs = _StaticObstacles[static_ind];

        if (!obs_broad_phase(obs, world_orig, max_dst, _ObstacleAgentRadius))
            continue;

        float cand_dst;
        float3 cand_n;

        if (ray_obs(obs, world_orig, world_dir, hit_dst, _ObstacleAgentRadius, cand_dst, cand_n) &&
            cand_dst < hit_dst)
        {
            found = true;
            hit_dst = cand_dst;
            hit_n = cand_n;
        }
    }

    for (uint dyn_ind = 0; dyn_ind < _DynamicObstacleCount; dyn_ind++)
    {
        ObstacleData obs = _DynamicObstacles[dyn_ind];

        if (!obs_broad_phase(obs, world_orig, max_dst, _ObstacleAgentRadius))
            continue;

        float cand_dst;
        float3 cand_n;

        if (ray_obs(obs, world_orig, world_dir, hit_dst, _ObstacleAgentRadius, cand_dst, cand_n) && cand_dst <
            hit_dst)
        {
            found = true;
            hit_dst = cand_dst;
            hit_n = cand_n;
        }
    }

    return found;
}

void apply_obs_safety(uint id, float3 prev_pos, inout float3 pos, inout float3 vel, float3 pref_dir, float boid_max_spd)
{
    float3 safe_prev = prev_pos;
    float3 safe_vel = vel;

    project_outside_all_obs(id, safe_prev, safe_vel, pref_dir, boid_max_spd);

    if (distance(safe_prev, prev_pos) > 0.000001)
    {
        pos = safe_prev;
        vel = safe_vel;
        return;
    }

    float3 mov = pos - prev_pos;
    float mov_dst = length(mov);

    if (mov_dst > 0.000001)
    {
        float3 mov_dir = mov / mov_dst;
        float hit_dst;
        float3 hit_n;

        if (find_nearest_swept_hit(prev_pos, mov_dir, mov_dst, hit_dst, hit_n))
        {
            pos = prev_pos + mov_dir * max(hit_dst - 0.002, 0.0);

            resolve_safety_vel(hit_n, pref_dir, vel, boid_max_spd);
        }
    }

    project_outside_all_obs(id, pos, vel, pref_dir, boid_max_spd);
}
