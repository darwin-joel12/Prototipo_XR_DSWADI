struct SwarmLifecycleData
{
    float4 lifecycle;
};

StructuredBuffer<SwarmLifecycleData> _ReadLifecycle;
StructuredBuffer<uint> _ReadAlive;

RWStructuredBuffer<SwarmLifecycleData> _WriteLifecycle;
RWStructuredBuffer<uint> _WriteAlive;
RWStructuredBuffer<uint> _LifecycleCounts;

int _LifetimeEnabled;
float _LifetimeMin;
float _LifetimeMax;
int _LifecycleActiveBoids;

SwarmLifecycleData begin_death(SwarmLifecycleData life)
{
    life.lifecycle.x = 3.0;
    return life;
}

groupshared uint swarm_remaining[64];

[numthreads(64, 1, 1)]
void cs_count_lifecycle(uint3 groupThreadID : SV_GroupThreadID)
{
    uint lane = groupThreadID.x;
    uint remaining = 0u;

    [loop]
    for (uint i = lane; i < (uint)_LifecycleActiveBoids; i += 64u)
        remaining += _ReadLifecycle[i].lifecycle.x < 2.5 ? 1u : 0u;

    swarm_remaining[lane] = remaining;

    GroupMemoryBarrierWithGroupSync();

    [unroll]
    for (uint stride = 32u; stride > 0u; stride >>= 1u)
    {
        if (lane < stride) swarm_remaining[lane] += swarm_remaining[lane + stride];
        GroupMemoryBarrierWithGroupSync();
    }

    if (lane == 0u)
        _LifecycleCounts[0] = swarm_remaining[0];
}
