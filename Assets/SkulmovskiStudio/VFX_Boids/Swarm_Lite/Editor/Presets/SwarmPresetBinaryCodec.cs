// -----------------------------------------------------------------------------
// SwarmPresetBinaryCodec.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using System.IO;
using System.Text;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Presets;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Presets
{
    internal static class SwarmPresetBinaryCodec
    {
        internal const int CurrentFormatVersion = 1;
        private const ushort MotionSectionVersion = 1;
        private const int MotionBytes = 18 * sizeof(float);
        private const int MaximumFileBytes = 1024 * 1024;
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("SWRM");
        private static readonly byte[] MotionTag = Encoding.ASCII.GetBytes("MOTN");

        internal static void Write(string path, SwarmPresetData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            data.Validate();
            var payload = EncodeMotionPayload(data);

            if (payload.Length != MotionBytes)
                throw new InvalidDataException("Unexpected MOTN payload length.");

            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Magic);
                writer.Write((ushort)CurrentFormatVersion);
                writer.Write((ushort)1);
                writer.Write(MotionTag);
                writer.Write(MotionSectionVersion);
                writer.Write((ushort)0);
                writer.Write((uint)payload.Length);
                writer.Write(ComputeCrc32(payload));
                writer.Write(payload);
            }
        }

        internal static SwarmPresetData Read(string path)
        {
            var info = new FileInfo(path);

            if (HasInvalidPresetFileSize(info))
                throw new InvalidDataException("Invalid .swarm file size.");

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var reader = new BinaryReader(stream))
            {
                var sectionCount = ReadFileHeader(reader);

                SwarmPresetData motion = null;

                for (var i = 0; i < sectionCount; i++)
                {
                    if (stream.Length - stream.Position < 16)
                        throw new InvalidDataException("Truncated .swarm section header.");

                    var tag = Encoding.ASCII.GetString(reader.ReadBytes(4));
                    int sectionVersion = reader.ReadUInt16();
                    var reserved = reader.ReadUInt16();
                    var size = reader.ReadUInt32();
                    var crc = reader.ReadUInt32();

                    if (HasInvalidSectionHeader(reserved, size, stream))
                        throw new InvalidDataException("Invalid .swarm section header or size.");

                    var payload = reader.ReadBytes((int)size);

                    if (HasDamagedSectionPayload(payload, size, crc))
                        throw new InvalidDataException($"Damaged .swarm section '{tag}' (CRC mismatch).");

                    if (tag != "MOTN")
                        continue;

                    if (motion != null)
                        throw new InvalidDataException("Duplicate MOTN section in .swarm preset.");

                    if (sectionVersion != MotionSectionVersion)
                        throw new InvalidDataException($"Unsupported MOTN section version {sectionVersion}.");

                    if (payload.Length != MotionBytes)
                        throw new InvalidDataException("Unexpected MOTN section length.");

                    using (var section = new BinaryReader(new MemoryStream(payload)))
                        motion = ReadMotion(section);

                    motion.Validate();
                }

                if (motion == null)
                    throw new InvalidDataException("The .swarm preset has no MOTN section.");

                return stream.Position != stream.Length
                    ? throw new InvalidDataException("Unexpected trailing data in .swarm preset.")
                    : motion;
            }
        }

        private static void RequireTag(BinaryReader reader, byte[] expected, string label)
        {
            var actual = reader.ReadBytes(expected.Length);

            if (actual.Length != expected.Length)
                throw new InvalidDataException($"Truncated {label} signature.");

            for (var i = 0; i < expected.Length; i++)
                if (actual[i] != expected[i])
                    throw new InvalidDataException($"Invalid {label} signature.");
        }

        private static void WriteMotion(BinaryWriter writer, SwarmPresetData v)
        {
            writer.Write(v.neighborRadius);
            writer.Write(v.separationRadius);
            writer.Write(v.cohesionWeight);
            writer.Write(v.alignmentWeight);
            writer.Write(v.separationWeight);
            writer.Write(v.maxSpeed);
            writer.Write(v.maxForce);
            writer.Write(v.wanderStrength);
            writer.Write(v.wanderFrequency);
            writer.Write(v.wanderPersistence);
            writer.Write(v.accelerationResponse);
            writer.Write(v.speedMultiplierMin);
            writer.Write(v.speedMultiplierMax);
            writer.Write(v.obstacleAgentRadius);
            writer.Write(v.obstacleDetectionDistance);
            writer.Write(v.obstacleProbeAngle);
            writer.Write(v.obstacleMaxTurnRate);
            writer.Write(v.obstacleMinSpeedFactor);
        }

        private static SwarmPresetData ReadMotion(BinaryReader reader) => new SwarmPresetData
        {
            neighborRadius = reader.ReadSingle(),
            separationRadius = reader.ReadSingle(),
            cohesionWeight = reader.ReadSingle(),
            alignmentWeight = reader.ReadSingle(),
            separationWeight = reader.ReadSingle(),
            maxSpeed = reader.ReadSingle(),
            maxForce = reader.ReadSingle(),
            wanderStrength = reader.ReadSingle(),
            wanderFrequency = reader.ReadSingle(),
            wanderPersistence = reader.ReadSingle(),
            accelerationResponse = reader.ReadSingle(),
            speedMultiplierMin = reader.ReadSingle(),
            speedMultiplierMax = reader.ReadSingle(),
            obstacleAgentRadius = reader.ReadSingle(),
            obstacleDetectionDistance = reader.ReadSingle(),
            obstacleProbeAngle = reader.ReadSingle(),
            obstacleMaxTurnRate = reader.ReadSingle(),
            obstacleMinSpeedFactor = reader.ReadSingle()
        };

        private static uint ComputeCrc32(byte[] bytes)
        {
            uint crc = 0xFFFFFFFFu;

            foreach (var value in bytes)
            {
                crc ^= value;

                for (var bit = 0; bit < 8; bit++)
                    crc = (crc >> 1) ^ ((crc & 1u) != 0u ? 0xEDB88320u : 0u);
            }

            return ~crc;
        }

        private static bool HasInvalidPresetFileSize(FileInfo info) => info.Length is < 24 or > MaximumFileBytes;
        private static bool HasInvalidSectionCount(int sectionCount) => sectionCount is < 1 or > 64;

        private static bool HasInvalidSectionHeader(ushort reserved, uint size, FileStream stream) =>
            reserved != 0 || size > MaximumFileBytes || size > stream.Length - stream.Position;

        private static bool HasDamagedSectionPayload(byte[] payload, uint size, uint crc) =>
            payload.Length != size || ComputeCrc32(payload) != crc;

        private static byte[] EncodeMotionPayload(SwarmPresetData data)
        {
            byte[] payload;

            using (var stream = new MemoryStream(MotionBytes))
            using (var writer = new BinaryWriter(stream))
            {
                WriteMotion(writer, data);
                writer.Flush();
                payload = stream.ToArray();
            }

            return payload;
        }

        private static int ReadFileHeader(BinaryReader reader)
        {
            RequireTag(reader, Magic, "SWRM");
            int formatVersion = reader.ReadUInt16();

            if (formatVersion != CurrentFormatVersion)
                throw new InvalidDataException($"Unsupported .swarm format version {formatVersion}.");

            int sectionCount = reader.ReadUInt16();

            if (HasInvalidSectionCount(sectionCount))
                throw new InvalidDataException("Invalid .swarm section count.");
            return sectionCount;
        }
    }
}
