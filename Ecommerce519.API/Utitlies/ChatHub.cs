using Microsoft.AspNetCore.SignalR;

namespace Ecommerce519.API.Utitlies
{
    public class ChatHub:Hub
    {
        public async Task SendMessage(string user,string message) {

            // if specify what user will send message to, we can use this code to get the userName from query string
            //Context.GetHttpContext().Request.Query["userName"];

            //await Clients.All.SendAsync("RecieveMessage",user,message);
            await Clients.Others.SendAsync("ReceiveMessage", user, message);
        }
    }
}
