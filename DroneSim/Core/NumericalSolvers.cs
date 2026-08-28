using System;
using UnityEngine;

namespace DroneSim.Core
{
    /// <summary>
    /// RK4 solver (unified for all simulations)
    /// </summary>
    public class Rk4Solver
    {
        public static float[] Step(Func<float, float[], float[]> derivative, float[] state, float t, float dt)
        {
            int n = state.Length;
            float[] k1 = derivative(t, state);
            float[] temp = new float[n];
            float[] k2, k3, k4;
            
            for (int i = 0; i < n; i++) temp[i] = state[i] + 0.5f * dt * k1[i];
            k2 = derivative(t + 0.5f * dt, temp);
            
            for (int i = 0; i < n; i++) temp[i] = state[i] + 0.5f * dt * k2[i];
            k3 = derivative(t + 0.5f * dt, temp);
            
            for (int i = 0; i < n; i++) temp[i] = state[i] + dt * k3[i];
            k4 = derivative(t + dt, temp);
            
            float[] result = new float[n];
            for (int i = 0; i < n; i++)
                result[i] = state[i] + dt / 6f * (k1[i] + 2f * k2[i] + 2f * k3[i] + k4[i]);
            
            return result;
        }
    }
}