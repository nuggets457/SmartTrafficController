namespace SmartTrafficController
{
    /// <summary>
    /// Controls pedestrian wait/walk signals at the intersection.
    /// </summary>
    public interface IPedestrianSignalManager
    {
        /// <summary>Returns a CSV status string for all managed pedestrian signal channels.</summary>
        string GetStatus();

        /// <summary>Enables or disables the pedestrian walk signal. Returns true on success.</summary>
        bool SetWalk(bool on);

        /// <summary>Enables or disables the pedestrian wait signal. Returns true on success.</summary>
        bool SetWait(bool on);

        /// <summary>Enables or disables audible pedestrian indicators. Returns true on success.</summary>
        bool SetAudible(bool on);
    }
}