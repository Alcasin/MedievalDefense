using System;

namespace MedievalDefense.Application
{
    public sealed class SimulationClock
    {
        public const float FixedStep = 1f / 30f;
        public const int MaxTicksPerFrame = 12;
        public const float MaxFrameDelta = 0.25f;
        public const float MaxBacklog = 2f;
        private float accumulator;
        public int Speed { get; private set; } = 1;
        public double SimulationTime { get; private set; }
        public float Accumulator => accumulator;
        public long TotalTicks { get; private set; }
        public int ClampedFrames { get; private set; }

        public bool SetSpeed(int speed)
        {
            if (speed < 1 || speed > 3) return false;
            Speed = speed; return true;
        }

        public int AdvanceFrame(float realDeltaTime, Func<float, bool> tick)
        {
            if (float.IsNaN(realDeltaTime) || float.IsInfinity(realDeltaTime) || realDeltaTime < 0 || tick == null)
                throw new ArgumentOutOfRangeException(nameof(realDeltaTime));
            if (realDeltaTime > MaxFrameDelta) { realDeltaTime = MaxFrameDelta; ClampedFrames++; }
            accumulator = Math.Min(MaxBacklog, accumulator + realDeltaTime * Speed);
            int executed = 0;
            while (accumulator + 0.0000001f >= FixedStep && executed < MaxTicksPerFrame)
            {
                accumulator -= FixedStep;
                if (accumulator < 0) accumulator = 0;
                SimulationTime += FixedStep; TotalTicks++; executed++;
                if (!tick(FixedStep)) break;
            }
            return executed;
        }

        public void ClearAccumulator() => accumulator = 0;
        public void Reset()
        {
            accumulator = 0; Speed = 1; SimulationTime = 0; TotalTicks = 0; ClampedFrames = 0;
        }
    }
}
