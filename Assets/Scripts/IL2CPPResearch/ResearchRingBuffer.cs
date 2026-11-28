using System;

namespace CyberArena.IL2CPPResearch
{
    /// <summary>
    /// Generic ring buffer demonstrating IL2CPP AOT generic type instantiation,
    /// value-type specialization vs reference-type generic sharing.
    /// </summary>
    [ResearchSymbol("Generics", "Fixed-capacity generic ring buffer for IL2CPP generic analysis")]
    public sealed class ResearchRingBuffer<T>
    {
        private readonly T[] buffer;
        private int writeIndex;
        private int count;

        public int Capacity => buffer.Length;
        public int Count => count;

        public ResearchRingBuffer(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
            }

            buffer = new T[capacity];
        }

        public void Push(T item)
        {
            buffer[writeIndex] = item;
            writeIndex = (writeIndex + 1) % buffer.Length;
            if (count < buffer.Length)
            {
                count++;
            }
        }

        public T GetLatestOrDefault()
        {
            if (count == 0)
            {
                return default;
            }

            var lastIndex = (writeIndex - 1 + buffer.Length) % buffer.Length;
            return buffer[lastIndex];
        }
    }

    /// <summary>
    /// Forces concrete AOT generic instantiations so they appear cleanly in IL2CPP metadata and native code.
    /// </summary>
    public static class ResearchGenericInstantiations
    {
        public static (int latestInt, ResearchTelemetryStruct latestStruct, ArenaDroneEntity latestEntity) ExerciseAll()
        {
            var intRing = new ResearchRingBuffer<int>(4);
            intRing.Push(10);
            intRing.Push(20);

            var structRing = new ResearchRingBuffer<ResearchTelemetryStruct>(4);
            structRing.Push(new ResearchTelemetryStruct(1, 3.5f, -1.2f, 1.0d));

            var entityRing = new ResearchRingBuffer<ArenaDroneEntity>(4);
            entityRing.Push(new ArenaDroneEntity(7, "ScoutDrone", 120f, 2.5f, 2));

            return (
                intRing.GetLatestOrDefault(),
                structRing.GetLatestOrDefault(),
                entityRing.GetLatestOrDefault());
        }
    }
}
