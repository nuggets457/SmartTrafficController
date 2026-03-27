namespace SmartTrafficController
{
    public interface IWebService
    {
        void LogEngineerRequired(string message);
        bool FaultDetected();
    }
}