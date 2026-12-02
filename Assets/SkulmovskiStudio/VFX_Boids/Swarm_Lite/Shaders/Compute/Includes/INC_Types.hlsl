struct BoidData
{
    float3 position;
    float3 velocity;
};

struct ObstacleData
{
    float4 position_type;
    float4 rotation;
    float4 shape;
    float4 wall_settings;
};

