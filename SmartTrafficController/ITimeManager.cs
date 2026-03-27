namespace SmartTrafficController
{
    public interface ITimeManager
    {
        string GetStatus();
        bool HasElapsedSeconds(int seconds);
    }
}