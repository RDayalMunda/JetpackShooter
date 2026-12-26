using System;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace JetpackShooter
{
    public static class LocalNetwork
    {
        /// <summary>This device's address on the Wi-Fi, or null when it is not on a network.</summary>
        public static string FindAddress()
        {
            string fallback = null;
            try
            {
                foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (network.OperationalStatus == OperationalStatus.Down || network.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties properties = network.GetIPProperties();
                    foreach (UnicastIPAddressInformation entry in properties.UnicastAddresses)
                    {
                        if (entry.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string address = entry.Address.ToString();
                        if (address.StartsWith("127.") || address.StartsWith("169.254.")) continue;
                        // Virtual adapters on a computer have no gateway. The real network does.
                        if (HasGateway(properties)) return address;
                        fallback ??= address;
                    }
                }
            }
            catch (Exception error) when (error is NetworkInformationException || error is NotSupportedException || error is NotImplementedException)
            {
                UnityEngine.Debug.LogWarning($"Could not read the network address: {error.Message}");
            }
            return fallback;
        }

        // Not every platform can list gateways.
        static bool HasGateway(IPInterfaceProperties properties)
        {
            try
            {
                foreach (GatewayIPAddressInformation gateway in properties.GatewayAddresses)
                    if (gateway.Address.AddressFamily == AddressFamily.InterNetwork && gateway.Address.ToString() != "0.0.0.0") return true;
            }
            catch (Exception error) when (error is NotSupportedException || error is NotImplementedException) { }
            return false;
        }
    }
}
