using System;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using Bazaar.Poolakey.Data;
using Bazaar.Poolakey.Callbacks;
using Bazaar.Data;

namespace Bazaar.Poolakey
{
    public class Payment : Bridge
    {
        private static readonly TimeSpan TrialEligibilityTimeout = TimeSpan.FromSeconds(15);

        PaymentConfiguration paymentConfiguration;
        private ConnectionCallbackProxy connection;
        public bool IsConnected => connection?.isConnected == true;
        public Payment(PaymentConfiguration paymentConfiguration) : base("com.farsitel.bazaar.PoolakeyBridge")
        {
            this.paymentConfiguration = paymentConfiguration;
        }

        public async Task<Result<bool>> Connect(Action<Result<bool>> onComplete = null)
        {
            Result<bool> result = Result<bool>.GetDefault();
            if (isAndroid)
            {
                var callback = new ConnectionCallbackProxy();
                connection = callback;
                bridge.Call("connect", paymentConfiguration.securityCheck.rsaPublicKey, callback);
                var pending = callback.taskCompletionSource.Task;
                using (var timeout = new CancellationTokenSource())
                {
                    if (await Task.WhenAny(pending, Task.Delay(TimeSpan.FromSeconds(15), timeout.Token)) == pending)
                    {
                        timeout.Cancel();
                        result = await pending;
                    }
                    else
                    {
                        if (connection == callback)
                            Disconnect();
                        result = new Result<bool>(Status.Failure, "Bazaar connection timed out.");
                    }
                }
            }
            else
            {
                await Task.Delay(1);
            }
            onComplete?.Invoke(result);
            return result;
        }
        public void Disconnect()
        {
            if (isAndroid && connection != null)
            {
                connection = null;
                bridge.Call("disconnect");
            }
        }
        public async Task<Result<List<SKUDetails>>> GetSkuDetails(IEnumerable<string> productIds, SKUDetails.Type type = SKUDetails.Type.all, Action<Result<List<SKUDetails>>> onComplete = null)
        {
            var result = Result<List<SKUDetails>>.GetDefault();
            if (isAndroid)
            {
                var callback = new SKUDetailsCallbackProxy();
                bridge.Call("getSkuDetails", type.ToString(), productIds, callback);
                result = await callback.taskCompletionSource.Task;

                result = await PopulateTrialEligibility(result);
            }
            else
            {
                await Task.Delay(1);
            }
            onComplete?.Invoke(result);
            return result;
        }
        public async Task<Result<List<SKUDetails>>> GetSkuDetails(string productIds, SKUDetails.Type type = SKUDetails.Type.all, Action<Result<List<SKUDetails>>> onComplete = null)
        {
            var result = Result<List<SKUDetails>>.GetDefault();
            if (isAndroid)
            {
                var callback = new SKUDetailsCallbackProxy();
                bridge.Call("getSkuDetails", type.ToString(), productIds, callback);
                result = await callback.taskCompletionSource.Task;

                result = await PopulateTrialEligibility(result);
            }
            else
            {
                await Task.Delay(1);
            }
            onComplete?.Invoke(result);
            return result;
        }

        private async Task<Result<List<SKUDetails>>> PopulateTrialEligibility(Result<List<SKUDetails>> result)
        {
            if (result.status != Status.Success)
                return result;

            var trial = result.data.Find(item => item.sku == "trial_subscription");
            if (trial == null)
                return result;

            var callback = new TrialSubscriptionCallbackProxy(trial);
            var pending = callback.taskCompletionSource.Task;
            using (var timeout = new CancellationTokenSource())
            {
                bridge.Call("checkTrialSubscriptionState", callback);
                var delay = Task.Delay(TrialEligibilityTimeout, timeout.Token);
                if (await Task.WhenAny(pending, delay) != pending)
                    return new Result<List<SKUDetails>>(Status.Failure, "Trial eligibility request timed out.");

                timeout.Cancel();
                await pending;
            }
            return result;
        }


        public async Task<Result<List<PurchaseInfo>>> GetPurchases(SKUDetails.Type type = SKUDetails.Type.all, Action<Result<List<PurchaseInfo>>> onComplete = null)
        {
            var result = Result<List<PurchaseInfo>>.GetDefault();
            if (isAndroid)
            {
                var callback = new PurchasesCallbackProxy();
                bridge.Call("getPurchases", type.ToString(), callback);
                result = await callback.taskCompletionSource.Task;
            }
            else
            {
                await Task.Delay(1);
            }
            onComplete?.Invoke(result);
            return result;
        }

        public async Task<Result<PurchaseInfo>> Purchase(string productId, SKUDetails.Type type = SKUDetails.Type.inApp, Action<Result<PurchaseInfo>> onStart = null, Action<Result<PurchaseInfo>> onComplete = null, string payload = "", string dynamicPriceToken = null)
        {
            var result = Result<PurchaseInfo>.GetDefault();
            if (isAndroid)
            {
                var callback = new PaymentCallbackProxy(onStart);
                bridge.Call("purchase", type.ToString(), productId, payload, dynamicPriceToken, callback);
                result = await callback.taskCompletionSource.Task;
            }
            else
            {
                await Task.Delay(1);
            }
            onComplete?.Invoke(result);
            return result;
        }

        public async Task<Result<bool>> Consume(string token, Action<Result<bool>> onComplete = null)
        {
            Result<bool> result = Result<bool>.GetDefault();
            if (isAndroid)
            {
                var callback = new ConsumeCallbackProxy();
                bridge.Call("consume", token, callback);
                result = await callback.taskCompletionSource.Task;
            }
            else
            {
                await Task.Delay(1);
            }
            onComplete?.Invoke(result);
            return result;
        }
    }
}