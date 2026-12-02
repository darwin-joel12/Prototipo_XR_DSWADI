float3 SwarmStableUp(in float3 vel, in float3 prevFwd, in float3 prevUp, in float2 data)
{
    const float eps = 1e-8;
    const float3 w_up = float3(0.0, 1.0, 0.0);
    const float3 w_right = float3(1.0, 0.0, 0.0);

    float correction = data.x;
    float dt = data.y;
    float old_fwd_sq = dot(prevFwd, prevFwd);
    float3 old_fwd = old_fwd_sq > eps ? prevFwd * rsqrt(max(old_fwd_sq, eps)) : float3(0.0, 0.0, 1.0);
    float spd_sq = dot(vel, vel);
    float3 fwd = spd_sq > eps ? vel * rsqrt(max(spd_sq, eps)) : old_fwd;
    float3 old_up = prevUp - old_fwd * dot(prevUp, old_fwd);
    float old_up_sq = dot(old_up, old_up);

    if (old_up_sq < eps)
    {
        float3 ref = abs(old_fwd.y) < 0.9 ? w_up : w_right;
        old_up = ref - old_fwd * dot(ref, old_fwd);
        old_up_sq = dot(old_up, old_up);
    }

    old_up *= rsqrt(max(old_up_sq, eps));

    float cosine = clamp(dot(old_fwd, fwd), -1.0, 1.0);
    float3 turn = cross(old_fwd, fwd);
    float3 up = old_up;

    if (cosine > -0.9999)
    {
        float3 first = cross(turn, old_up);
        up = old_up + first + cross(turn, first) / (1.0 + cosine);
    }

    up -= fwd * dot(up, fwd);

    float up_sq = dot(up, up);

    if (up_sq < eps)
    {
        float3 ref = abs(fwd.y) < 0.9 ? w_up : w_right;
        up = ref - fwd * dot(ref, fwd);
        up_sq = dot(up, up);
    }

    up *= rsqrt(max(up_sq, eps));

    float3 projected_world_up = w_up - fwd * dot(w_up, fwd);
    float up_ref_length = length(projected_world_up);

    if (up_ref_length > 1e-4 && dt > 0.0)
    {
        float3 target_up = projected_world_up / up_ref_length;
        float error_sin = dot(fwd, cross(up, target_up));
        float error_cos = clamp(dot(up, target_up), -1.0, 1.0);
        float roll_error = atan2(error_sin, error_cos);
        float corr_weight = smoothstep(0.20, 0.60, up_ref_length);
        float max_corr = correction * min(dt, 0.10);
        float new_corr = clamp(roll_error, -max_corr, max_corr) * corr_weight;

        up = up * cos(new_corr) + cross(fwd, up) * sin(new_corr);
    }

    up -= fwd * dot(up, fwd);

    return up * rsqrt(max(dot(up, up), eps));
}
