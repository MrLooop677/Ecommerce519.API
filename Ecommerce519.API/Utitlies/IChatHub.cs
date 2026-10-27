namespace Ecommerce519.API.Utitlies
{
    public interface IChatHub
    {
        Task RecieveMessage(string message);

    }
}
