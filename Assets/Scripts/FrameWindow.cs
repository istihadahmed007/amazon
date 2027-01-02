using System;

namespace AmazonSurvival
{
    // Keep the sample ring chronological. Only sort a scratch copy at display cadence.
    public sealed class FrameWindow
    {
        readonly float[] frames, scratch;
        int cursor;
        public int Count { get; private set; }
        public float MeanMs { get; private set; }
        public float LowFps { get; private set; }

        public FrameWindow(int capacity)
        {
            frames = new float[capacity];
            scratch = new float[capacity];
        }

        public void Reset()
        {
            cursor = Count = 0;
            MeanMs = LowFps = 0;
        }

        public void Add(float seconds)
        {
            if (!(seconds > 0) || float.IsInfinity(seconds)) return;
            frames[cursor] = seconds * 1000;
            cursor = (cursor + 1) % frames.Length;
            Count = Math.Min(Count + 1, frames.Length);
        }

        public void Measure()
        {
            if (Count == 0) return;
            Array.Copy(frames, scratch, Count);
            Array.Sort(scratch, 0, Count);
            int slow = (Count + 99) / 100;
            double total = 0, tail = 0;
            for (int i = 0; i < Count; i++)
            {
                total += scratch[i];
                if (i >= Count - slow) tail += scratch[i];
            }
            MeanMs = (float)(total / Count);
            LowFps = (float)(1000 * slow / tail);
        }
    }
}
