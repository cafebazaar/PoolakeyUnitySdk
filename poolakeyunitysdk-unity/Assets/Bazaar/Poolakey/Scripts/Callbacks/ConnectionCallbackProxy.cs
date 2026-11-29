using Bazaar.Data;
using Bazaar.Callbacks;
using System.Threading.Tasks;

namespace Bazaar.Poolakey.Callbacks
{
    public class ConnectionCallbackProxy : CallbackProxy<bool>
    {
        public volatile bool isConnected;

        public ConnectionCallbackProxy() : base("com.farsitel.bazaar.callback.ConnectionCallback")
        {
            taskCompletionSource = new TaskCompletionSource<Result<bool>>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        void onConnect()
        {
            isConnected = true;
            taskCompletionSource.TrySetResult(new Result<bool>(Status.Success, "Connection Succeed.") { data = true });
        }

        void onDisconnect()
        {
            isConnected = false;
            taskCompletionSource.TrySetResult(new Result<bool>(Status.Disconnected, "Connection Disconnect.") { data = false });
        }

        void onFailure(string message, string stackTrace)
        {
            isConnected = false;
            taskCompletionSource.TrySetResult(new Result<bool>(Status.Failure, message, stackTrace) { data = false });
        }
    }
}
