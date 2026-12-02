using System;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Presets
{
    // Only boid motion and obstacle avoidance response. No scene references or spatial setup.
    [Serializable]
    public sealed class SwarmPresetData
    {
        // Flocking
        public float neighborRadius = 2.5f;
        public float separationRadius = 0.65f;
        public float cohesionWeight = 0.65f;
        public float alignmentWeight = 2.2f;
        public float separationWeight = 1.4f;
        public float maxSpeed = 3.0f;
        public float maxForce = 1.2f;

        // Wander and motion response
        public float wanderStrength = 0.02f;
        public float wanderFrequency = 0.6f;
        public float wanderPersistence = 0.0f;
        public float accelerationResponse = 1.0f;
        public float speedMultiplierMin = 1.0f;
        public float speedMultiplierMax = 1.0f;

        // Obstacle avoidance response (not obstacle geometry)
        public float obstacleAgentRadius = 0.12f;
        public float obstacleDetectionDistance = 3.5f;
        public float obstacleProbeAngle = 55.0f;
        public float obstacleMaxTurnRate = 120.0f;
        public float obstacleMinSpeedFactor = 0.20f;

        public static SwarmPresetData CreateDefaults() => new SwarmPresetData();

        public SwarmPresetData Clone() => (SwarmPresetData)MemberwiseClone();

        public void Validate()
        {
            CheckRange(nameof(neighborRadius), neighborRadius, 0.01f, 100000.0f);
            CheckRange(nameof(separationRadius), separationRadius, 0.01f, neighborRadius);
            CheckRange(nameof(cohesionWeight), cohesionWeight, 0.0f, 100000.0f);
            CheckRange(nameof(alignmentWeight), alignmentWeight, 0.0f, 100000.0f);
            CheckRange(nameof(separationWeight), separationWeight, 0.0f, 100000.0f);
            CheckRange(nameof(maxSpeed), maxSpeed, 0.01f, 100000.0f);
            CheckRange(nameof(maxForce), maxForce, 0.01f, 100000.0f);
            CheckRange(nameof(wanderStrength), wanderStrength, 0.0f, 100000.0f);
            CheckRange(nameof(wanderFrequency), wanderFrequency, 0.0f, 100000.0f);
            CheckRange(nameof(wanderPersistence), wanderPersistence, 0.0f, 100000.0f);
            CheckRange(nameof(accelerationResponse), accelerationResponse, 0.0f, 100000.0f);
            CheckRange(nameof(speedMultiplierMin), speedMultiplierMin, 0.5f, 1.0f);
            CheckRange(nameof(speedMultiplierMax), speedMultiplierMax, 1.0f, 1.5f);
            CheckRange(nameof(obstacleAgentRadius), obstacleAgentRadius, 0.0f, 100000.0f);
            CheckRange(nameof(obstacleDetectionDistance), obstacleDetectionDistance, 0.01f, 100000.0f);
            CheckRange(nameof(obstacleProbeAngle), obstacleProbeAngle, 10.0f, 85.0f);
            CheckRange(nameof(obstacleMaxTurnRate), obstacleMaxTurnRate, 1.0f, 1080.0f);
            CheckRange(nameof(obstacleMinSpeedFactor), obstacleMinSpeedFactor, 0.05f, 1.0f);
        }

        private static void CheckRange(string field, float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < min || value > max)
                throw new ArgumentOutOfRangeException(field, value,
                    $"Swarm preset field '{field}' must be a finite value between {min} and {max}.");
        }
    }
}
