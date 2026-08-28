using System;
using UnityEngine;
using Aero.Sim;

namespace Aero
{
    /// <summary>
    /// DJI-style flight controller with multiple flight modes
    /// </summary>
    public class DjiFlightController
    {
        public DjiFlightMode CurrentMode { get; private set; } = DjiFlightMode.P_Mode;
        public DroneParams Params { get; private set; }
        
        private DroneCore.PidController attitudePid;
        private DroneCore.PidController ratePid;
        private DroneCore.PidController positionPid;
        private DroneCore.PidController altitudePid;
        
        private Quaternion desiredRotation = Quaternion.identity;
        private Vector3 desiredPosition;
        private Vector3 homePosition;
        private bool positionHoldEnabled = true;
        
        public DjiFlightController()
        {
            Params = DroneParams.DJI_Mavic3();
            InitializePids();
            homePosition = Vector3.zero;
            desiredPosition = homePosition;
        }
        
        private void InitializePids()
        {
            attitudePid = new DroneCore.PidController(Params.kpAttitude, Params.kiAttitude, Params.kdAttitude);
            ratePid = new DroneCore.PidController(Params.kpRate, Params.kiRate, Params.kdRate);
            positionPid = new DroneCore.PidController(Params.kpPosition, Params.kiPosition, Params.kdPosition);
            altitudePid = new DroneCore.PidController(2f, 0.1f, 1f);
        }
        
        public void SetMode(DjiFlightMode mode)
        {
            if (CurrentMode == mode) return;
            
            CurrentMode = mode;
            switch (mode)
            {
                case DjiFlightMode.P_Mode:
                    Params = DroneParams.DJI_Mavic3();
                    positionHoldEnabled = true;
                    break;
                case DjiFlightMode.S_Mode:
                    Params = DroneParams.DJI_FPV_SMode();
                    positionHoldEnabled = false;
                    break;
                                case DjiFlightMode.A_Mode:
                    var aParams = DroneParams.DJI_Mavic3();
                    aParams.maxTiltAngle = 35f;
                    Params = aParams;
                    positionHoldEnabled = false;
                    break;
                                case DjiFlightMode.Manual:
                    var mParams = DroneParams.DJI_Mavic3();
                    mParams.maxTiltAngle = 90f;
                    Params = mParams;
                    positionHoldEnabled = false;
                    break;
            }
            InitializePids();
        }
        
        public void SetHome(Vector3 position)
        {
            homePosition = position;
            desiredPosition = position;
        }
        
        public void ReturnToHome()
        {
            desiredPosition = homePosition;
            positionHoldEnabled = true;
        }
        
        public Vector4 ProcessInput(in ControlInput input, in DroneState state, float dt)
        {
            float pitchStick = DroneCore.ApplyStickCurve(input.Pitch);
            float rollStick = DroneCore.ApplyStickCurve(input.Roll);
            float yawStick = DroneCore.ApplyStickCurve(input.Yaw);
            float throttleStick = DroneCore.ApplyThrottleDeadzone(input.Throttle, Params.hoverThrottle);
            
            float maxTilt = Params.maxTiltAngle * Mathf.Deg2Rad;
            float desiredPitch = pitchStick * maxTilt;
            float desiredRoll = rollStick * maxTilt;
            
            float maxYawRate = Params.maxYawRate * Mathf.Deg2Rad;
            float desiredYawRate = yawStick * maxYawRate;
            
            Vector3 currentEuler = state.rotation.eulerAngles;
            float desiredYaw = currentEuler.y + desiredYawRate * dt * Mathf.Rad2Deg;
            desiredRotation = Quaternion.Euler(desiredPitch * Mathf.Rad2Deg, desiredYaw, desiredRoll * Mathf.Rad2Deg);
            
            if (positionHoldEnabled && Mathf.Abs(input.Pitch) < 0.05f && Mathf.Abs(input.Roll) < 0.05f)
            {
                Vector3 posError = desiredPosition - state.position;
                float posPitch = Mathf.Clamp(-positionPid.Update(posError.z, dt), -maxTilt, maxTilt);
                float posRoll = Mathf.Clamp(positionPid.Update(posError.x, dt), -maxTilt, maxTilt);
                desiredRotation = Quaternion.Euler(posPitch * Mathf.Rad2Deg, desiredYaw, posRoll * Mathf.Rad2Deg);
            }
            
            Vector3 desiredRates = DroneCore.AttitudeController(state.rotation, desiredRotation, attitudePid, dt);
            Vector3 motorCmds = DroneCore.RateController(state.angularVelocity, desiredRates, ratePid, dt);
            
            return DroneCore.MotorMix(throttleStick, motorCmds.x, motorCmds.z, motorCmds.y, Params);
        }
        
        public bool IsHovering(in ControlInput input)
        {
            float deadzone = 0.1f;
            return Mathf.Abs(input.Pitch) < deadzone &&
                   Mathf.Abs(input.Roll) < deadzone &&
                   Mathf.Abs(input.Yaw) < deadzone;
        }
    }
}
