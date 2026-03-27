namespace SmartTrafficController
{
    public interface IVehicleSignalManager
    {
        string GetStatus();
        bool SetAllRed();
        bool SetAllGreen();
    }
}