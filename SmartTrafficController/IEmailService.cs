namespace SmartTrafficController
{
    public interface IEmailService
    {
        void SendMail(string to, string subject, string message);
    }
}