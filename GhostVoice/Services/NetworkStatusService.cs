using GhostVoice.Utils;
using System.Net.Http;
using System.Net.NetworkInformation;

namespace GhostVoice.Services;

public static class NetworkStatusService
{
    private const int ConnectivityTimeoutSeconds = 3;

    private static readonly Uri ConnectivityCheckUri = new(
        "https://speech.platform.bing.com/consumer/speech/synthesize/readaloud/edge/v1");

    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(ConnectivityTimeoutSeconds)
    };

    public static async Task<bool> IsInternetAvailableAsync(CancellationToken cancellationToken = default)
    {
        if (!IsNetworkAdapterAvailable())
            return false;

        return await CanReachTtsEndpointAsync(cancellationToken);
    }

    private static async Task<bool> CanReachTtsEndpointAsync(CancellationToken cancellationToken)
    {
        try
        {
            bool? headResult = await TryConnectivityRequestAsync(HttpMethod.Head, cancellationToken);
            if (headResult is not null)
                return headResult.Value;

            bool? getResult = await TryConnectivityRequestAsync(HttpMethod.Get, cancellationToken);
            return getResult ?? false;
        }
        catch (OperationCanceledException exception)
        {
            LogUtils.Warning($"Internet connectivity check failed. Message={exception.Message}");
            return false;
        }
    }

    private static async Task<bool?> TryConnectivityRequestAsync(
        HttpMethod method,
        CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = new(method, ConnectivityCheckUri);
            using HttpResponseMessage response = await HttpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            bool isAvailable = IsReachableStatusCode(response);
            LogUtils.Info(
                $"Internet connectivity checked. Method={method}, IsAvailable={isAvailable}, StatusCode={(int)response.StatusCode}");
            return isAvailable;
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogUtils.Warning(
                $"Internet connectivity request timed out. Method={method}, Message={exception.Message}");
            return null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            LogUtils.Warning(
                $"Internet connectivity request failed. Method={method}, Message={exception.Message}");
            return null;
        }
    }

    private static bool IsReachableStatusCode(HttpResponseMessage response) =>
        (int)response.StatusCode < 500;

    private static bool IsNetworkAdapterAvailable()
    {
        try
        {
            bool isAvailable = NetworkInterface.GetIsNetworkAvailable();
            LogUtils.Info($"Network adapter availability checked. IsAvailable={isAvailable}");
            return isAvailable;
        }
        catch (Exception exception)
        {
            LogUtils.Error("Network adapter availability check failed.", exception);
            return false;
        }
    }
}
