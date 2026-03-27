using System;

namespace SmartTrafficController
{
    /// <summary>
    /// Manages vehicle flow and pedestrian crossing at a smart traffic intersection.
    /// Coordinates with VehicleSignalManager, PedestrianSignalManager, TimeManager,
    /// WebService, and EmailService through their respective interfaces.
    /// </summary>
    public class TrafficController
    {
        // ── Object variables ──────────────────────────────────────────────────
        private string _intersectionId;
        private string _vehicleSignalState;
        private string _pedestrianSignalState;

        // True only when dependencies are injected via the 6-param constructor
        private readonly bool _hasDependencies;

        // ── Dependencies ──────────────────────────────────────────────────────
        private readonly IVehicleSignalManager _vehicleSignalManager;
        private readonly IPedestrianSignalManager _pedestrianSignalManager;
        private readonly ITimeManager _timeManager;
        private readonly IWebService _webService;
        private readonly IEmailService _emailService;

        // ── Valid state sets ──────────────────────────────────────────────────
        // Normal-operation states only (used by the 3-param constructor)
        private static readonly string[] ValidVehicleStartStates =
            { "red", "redamber", "green", "amber" };

        private static readonly string[] ValidPedestrianStartStates =
            { "wait", "walk" };

        // ═════════════════════════════════════════════════════════════════════
        // Constructors
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// L1R1/L1R2/L1R4 – Single-parameter constructor.
        /// Stores intersectionID in lowercase; initialises vehicle to "amber", pedestrian to "wait".
        /// </summary>
        public TrafficController(string id)
        {
            _intersectionId = id.ToLower();
            _vehicleSignalState = "amber";
            _pedestrianSignalState = "wait";
            _hasDependencies = false;
        }

        /// <summary>
        /// L2R2 – Three-parameter constructor.
        /// Accepts a specific normal-operation starting state (case-insensitive).
        /// Throws ArgumentException if either start state is invalid or out-of-service.
        /// </summary>
        public TrafficController(string id, string vehicleStartState, string pedestrianStartState)
        {
            if (vehicleStartState == null || !IsValidVehicleStartState(vehicleStartState))
                throw new ArgumentException(
                    "Argument Exception: TrafficController can only be initialised to the following states: " +
                    "'green', 'amber', 'red', 'redamber' for the vehicle signals and " +
                    "'wait' or 'walk' for the pedestrian signal");

            if (pedestrianStartState == null || !IsValidPedestrianStartState(pedestrianStartState))
                throw new ArgumentException(
                    "Argument Exception: TrafficController can only be initialised to the following states: " +
                    "'green', 'amber', 'red', 'redamber' for the vehicle signals and " +
                    "'wait' or 'walk' for the pedestrian signal");

            _intersectionId = id.ToLower();
            _vehicleSignalState = vehicleStartState.ToLower();
            _pedestrianSignalState = pedestrianStartState.ToLower();
            _hasDependencies = false;
        }

        /// <summary>
        /// L2R3 – Six-parameter dependency-injection constructor.
        /// Injects all five hardware/service dependencies via interfaces.
        /// Initialises vehicle to "amber" and pedestrian to "wait".
        /// </summary>
        public TrafficController(
            string id,
            IVehicleSignalManager v,
            IPedestrianSignalManager p,
            ITimeManager t,
            IWebService w,
            IEmailService e)
        {
            _intersectionId = id.ToLower();
            _vehicleSignalState = "amber";
            _pedestrianSignalState = "wait";
            _vehicleSignalManager = v;
            _pedestrianSignalManager = p;
            _timeManager = t;
            _webService = w;
            _emailService = e;
            _hasDependencies = true;
        }

        // ═════════════════════════════════════════════════════════════════════
        // Getters / Setters
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>Returns the current intersection ID.</summary>
        public string GetIntersectionID() => _intersectionId;

        /// <summary>Returns the current vehicle signal state.</summary>
        public string GetCurrentVehicleSignalState() => _vehicleSignalState;

        /// <summary>Returns the current pedestrian signal state.</summary>
        public string GetCurrentPedestrianSignalState() => _pedestrianSignalState;

        /// <summary>L1R3 – Sets intersectionID, converting uppercase letters to lowercase.</summary>
        public void SetIntersectionID(string id)
        {
            _intersectionId = id.ToLower();
        }

        // ═════════════════════════════════════════════════════════════════════
        // L1R5 – SetStateDirect (bypasses transition rules)
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// L1R5 – Directly sets vehicle and pedestrian states without transition validation.
        /// Accepts any valid state string (case-insensitive).
        /// Returns false and leaves state unchanged if either value is invalid.
        /// </summary>
        public bool SetStateDirect(string vehicleSignalState, string pedestrianSignalState)
        {
            if (!IsValidVehicleState(vehicleSignalState) || !IsValidPedestrianState(pedestrianSignalState))
                return false;

            _vehicleSignalState = vehicleSignalState.ToLower();
            _pedestrianSignalState = pedestrianSignalState.ToLower();
            return true;
        }

        // ═════════════════════════════════════════════════════════════════════
        // L2R1 – SetCurrentState (transition-validated)
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// L2R1 – Changes signal states only if the transition is valid per the state diagram.
        /// L3R1/L3R2 – Orchestrates hardware calls for amber→red and redamber→green.
        /// L3R3 – Triggers fault detection when transitioning into oosv/oosp.
        /// Returns false on invalid state name, invalid transition, or hardware failure.
        /// </summary>
        public bool SetCurrentState(string vehicleSignalState, string pedestrianSignalState)
        {
            // Invalid state name → simply return false (no fault triggered)
            if (!IsValidVehicleState(vehicleSignalState) || !IsValidPedestrianState(pedestrianSignalState))
                return false;

            string newVehicle = vehicleSignalState.ToLower();
            string newPedestrian = pedestrianSignalState.ToLower();

            // oosv has no valid outgoing transitions
            if (_vehicleSignalState == "oosv")
                return false;

            // Validate the requested transition against the state diagram
            if (!IsValidTransition(_vehicleSignalState, newVehicle))
                return false;

            // ── L3R1 – amber → red: wait 3 s, activate red + walk signals ──
            if (_vehicleSignalState == "amber" && newVehicle == "red" && _hasDependencies)
            {
                return HandleAmberToRedTransition(newVehicle, newPedestrian);
            }

            // ── L3R2 – redamber → green: wait 3 s, activate green, disable pedestrian walk ──
            if (_vehicleSignalState == "redamber" && newVehicle == "green" && _hasDependencies)
            {
                return HandleRedAmberToGreenTransition(newVehicle, newPedestrian);
            }

            // Apply the new states
            _vehicleSignalState = newVehicle;
            _pedestrianSignalState = newPedestrian;

            // L3R3 – if the new state is out-of-service, trigger fault detection
            if (_vehicleSignalState == "oosv" && _hasDependencies)
            {
                _webService.FaultDetected();
                TryLogEngineerRequired("out of service");
            }

            return true;
        }

        // ═════════════════════════════════════════════════════════════════════
        // L2R4 / L3R4 – GetStatusReport
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// L2R4 – Concatenates status strings from all three managers (vehicle, pedestrian, timer).
        /// L3R4 – If any device reports a FAULT, logs the specific faulty device types via IWebService.
        /// L3R5 – If the web service call throws, sends a fallback email via IEmailService.
        /// </summary>
        public string GetStatusReport()
        {
            if (!_hasDependencies)
                return string.Empty;

            string vehicleStatus = _vehicleSignalManager.GetStatus();
            string pedestrianStatus = _pedestrianSignalManager.GetStatus();
            string timerStatus = _timeManager.GetStatus();

            // L3R4 – build fault string containing only the names of faulty device types
            string faultDevices = string.Empty;

            if (vehicleStatus.Contains("FAULT"))
                faultDevices += "VehicleSignal,";

            if (pedestrianStatus.Contains("FAULT"))
                faultDevices += "PedestrianSignal,";

            if (timerStatus.Contains("FAULT"))
                faultDevices += "Timer,";

            // Only call LogEngineerRequired when at least one fault was detected
            if (faultDevices.Length > 0)
                TryLogEngineerRequired(faultDevices);

            // Return all three statuses concatenated in order: vehicle, pedestrian, timer
            return $"{vehicleStatus}{pedestrianStatus}{timerStatus}";
        }

        // ═════════════════════════════════════════════════════════════════════
        // Private hardware transition helpers
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// L3R1 – Handles the amber → red transition.
        /// Waits 3 seconds, then sets all vehicle signals red and enables pedestrian walk + audible.
        /// Returns false (leaving state unchanged) if any hardware call fails.
        /// </summary>
        private bool HandleAmberToRedTransition(string newVehicle, string newPedestrian)
        {
            // 3-second delay must elapse before proceeding
            if (!_timeManager.HasElapsedSeconds(3))
                return false;

            // Activate all red vehicle signals
            if (!_vehicleSignalManager.SetAllRed())
                return false;

            // Enable pedestrian walk signal
            if (!_pedestrianSignalManager.SetWalk(true))
                return false;

            // Enable audible pedestrian indicator
            if (!_pedestrianSignalManager.SetAudible(true))
                return false;

            _vehicleSignalState = newVehicle;
            _pedestrianSignalState = newPedestrian;
            return true;
        }

        /// <summary>
        /// L3R2 – Handles the redamber → green transition.
        /// Waits 3 seconds, disables walk + audible, enables wait, then sets all signals green.
        /// Returns false (leaving state unchanged) if any hardware call fails.
        /// </summary>
        private bool HandleRedAmberToGreenTransition(string newVehicle, string newPedestrian)
        {
            // 3-second delay must elapse before proceeding
            if (!_timeManager.HasElapsedSeconds(3))
                return false;

            // Disable pedestrian walk signal
            if (!_pedestrianSignalManager.SetWalk(false))
                return false;

            // Disable audible indicator
            if (!_pedestrianSignalManager.SetAudible(false))
                return false;

            // Enable pedestrian wait signal
            if (!_pedestrianSignalManager.SetWait(true))
                return false;

            // Set all vehicle signals to green
            if (!_vehicleSignalManager.SetAllGreen())
                return false;

            _vehicleSignalState = newVehicle;
            _pedestrianSignalState = newPedestrian;
            return true;
        }

        /// <summary>
        /// L3R5 – Attempts to log an engineer-required message via IWebService.
        /// If the call throws, falls back to sending an alert email via IEmailService.
        /// </summary>
        private void TryLogEngineerRequired(string message)
        {
            try
            {
                _webService.LogEngineerRequired(message);
            }
            catch (Exception ex)
            {
                // Web service unavailable — send fallback email alert
                _emailService.SendMail(
                    "transportoffice@gmail.com",
                    "failed to log out of service",
                    ex.Message);
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Private state validation helpers
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>All valid vehicle states including out-of-service (used by SetStateDirect/SetCurrentState).</summary>
        private static bool IsValidVehicleState(string state)
        {
            if (string.IsNullOrEmpty(state)) return false;
            state = state.ToLower();
            return state == "red" || state == "redamber" ||
                   state == "green" || state == "amber" || state == "oosv";
        }

        /// <summary>All valid pedestrian states including out-of-service (used by SetStateDirect/SetCurrentState).</summary>
        private static bool IsValidPedestrianState(string state)
        {
            if (string.IsNullOrEmpty(state)) return false;
            state = state.ToLower();
            return state == "wait" || state == "walk" || state == "oosp";
        }

        /// <summary>Normal-operation vehicle states only (used by the 3-param constructor).</summary>
        private static bool IsValidVehicleStartState(string state)
        {
            if (string.IsNullOrEmpty(state)) return false;
            state = state.ToLower();
            return state == "red" || state == "redamber" ||
                   state == "green" || state == "amber";
        }

        /// <summary>Normal-operation pedestrian states only (used by the 3-param constructor).</summary>
        private static bool IsValidPedestrianStartState(string state)
        {
            if (string.IsNullOrEmpty(state)) return false;
            state = state.ToLower();
            return state == "wait" || state == "walk";
        }

        /// <summary>
        /// Checks whether a vehicle state transition is allowed by the state diagram.
        /// Any state can transition to oosv (fault/out-of-service).
        /// </summary>
        private static bool IsValidTransition(string current, string next)
        {
            // Out-of-service is always a permitted destination
            if (next == "oosv") return true;

            return (current == "amber" && next == "red") ||
                   (current == "red" && next == "redamber") ||
                   (current == "redamber" && next == "green") ||
                   (current == "green" && next == "amber");
        }
    }
}