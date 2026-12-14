using UnityEngine;

namespace ForestSpiritFresh
{
    // One independently weighted override per visible arm. Upper-arm, forearm
    // and wrist angles are local to the same hierarchy as the base animation.
    public enum SpiritArmSide { Near, Far }

    internal sealed class SpiritArmLayer
    {
        sealed class Channel
        {
            public Vector3 desired, current;
            public float weight, target;
        }

        readonly Channel[] arms = { new Channel(), new Channel() };

        public void Set(SpiritArmSide side, Vector3 localAngles, float weight)
        {
            var c = arms[(int)side];
            c.desired = localAngles;
            c.target = Mathf.Clamp01(weight);
            if (c.weight <= .0001f) c.current = localAngles;
        }

        public void Clear(SpiritArmSide side) => arms[(int)side].target = 0f;
        public float Weight(SpiritArmSide side) => arms[(int)side].weight;

        public void Reset()
        {
            foreach (var c in arms) c.weight = c.target = 0f;
        }

        public void Apply(float[] pose, float dt, bool enabled)
        {
            for (int i = 0; i < arms.Length; i++)
            {
                var c = arms[i];
                float w = enabled ? c.target : 0f;
                c.weight = Mathf.MoveTowards(c.weight, w, dt * (w > c.weight ? 12f : 8f));
                if (!enabled || c.weight <= 0f) continue;
                float mix = Mathf.SmoothStep(0f, 1f, c.weight);
                int shoulder = i == 0 ? 15 : 18;
                for (int joint = 0; joint < 3; joint++)
                {
                    c.current[joint] = Mathf.LerpAngle(c.current[joint], c.desired[joint], 1f - Mathf.Exp(-21f * dt));
                    pose[shoulder + joint] = Mathf.LerpAngle(pose[shoulder + joint], c.current[joint], mix);
                }
            }
        }
    }
}