using UnityEngine;

namespace EscapeTheFlood.Enemy
{
    /// <summary>
    /// Tail swimming parameters for a given AI gait (Patrol, Chase, Attack).
    /// </summary>
    public readonly struct SharkTailGait
    {
        public readonly float CpuSwimAmount;
        public readonly float CpuSpeed;
        public readonly float CpuAmplitude;
        public readonly float ShaderFrequency;
        public readonly float ShaderSwimSpeed;
        public readonly float ShaderAmplitude;

        public SharkTailGait(
            float cpuSwimAmount,
            float cpuSpeed,
            float cpuAmplitude,
            float shaderFrequency,
            float shaderSwimSpeed,
            float shaderAmplitude)
        {
            CpuSwimAmount = cpuSwimAmount;
            CpuSpeed = cpuSpeed;
            CpuAmplitude = cpuAmplitude;
            ShaderFrequency = shaderFrequency;
            ShaderSwimSpeed = shaderSwimSpeed;
            ShaderAmplitude = shaderAmplitude;
        }
    }

    /// <summary>
    /// Drives either CPU procedural tail bending (SharkTailWave) or Shader Graph material properties
    /// via a cached MaterialPropertyBlock.
    /// </summary>
    public class SharkTailAnimator
    {
        private static readonly int PhasePropId = Shader.PropertyToID("_Phase");
        private static readonly int SwimSpeedPropId = Shader.PropertyToID("_SwimSpeed");
        private static readonly int AmplitudePropId = Shader.PropertyToID("_Amplitude");
        private static readonly int TurnPropId = Shader.PropertyToID("_Turn");

        private MaterialPropertyBlock propertyBlock;
        private float accumulatedPhase;

        /// <summary>
        /// Updates CPU SharkTailWave and/or Shader Graph tail undulation properties for the current frame.
        /// </summary>
        public void UpdateAnimation(
            in SharkTailGait gait,
            float currentTurn,
            bool useCpuTailWave,
            SharkTailWave tailWave,
            Renderer sharkRenderer,
            float dt)
        {
            if (tailWave != null)
            {
                tailWave.enabled = useCpuTailWave;
                if (useCpuTailWave)
                {
                    tailWave.swim = gait.CpuSwimAmount;
                    tailWave.speed = gait.CpuSpeed;
                    tailWave.amplitude = gait.CpuAmplitude;
                }
            }

            if (sharkRenderer != null)
            {
                accumulatedPhase += gait.ShaderFrequency * dt;
                if (accumulatedPhase > 628.3185f)
                {
                    accumulatedPhase -= 628.3185f;
                }

                if (propertyBlock == null)
                {
                    propertyBlock = new MaterialPropertyBlock();
                }

                sharkRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetFloat(PhasePropId, accumulatedPhase);
                propertyBlock.SetFloat(SwimSpeedPropId, gait.ShaderSwimSpeed);
                propertyBlock.SetFloat(AmplitudePropId, useCpuTailWave ? 0f : gait.ShaderAmplitude);
                propertyBlock.SetFloat(TurnPropId, currentTurn);
                sharkRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
