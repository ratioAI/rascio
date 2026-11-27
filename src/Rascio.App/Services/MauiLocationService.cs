using Rascio.App.Core.Places;

namespace Rascio.App.Services;

/// <summary>GPS ueber MAUI Essentials. Grobe Genauigkeit reicht: der Server rechnet ohnehin in 11-km-Zellen.</summary>
public sealed class MauiLocationService : ILocationService
{
    public async Task<(double Latitude, double Longitude)?> GetCurrentAsync(CancellationToken ct)
    {
        try
        {
            var status = await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var current = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                return current == PermissionStatus.Granted
                    ? current
                    : await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            });
            if (status != PermissionStatus.Granted) return null;

            var location = await Geolocation.Default.GetLastKnownLocationAsync()
                           ?? await Geolocation.Default.GetLocationAsync(
                               new GeolocationRequest(GeolocationAccuracy.Low, TimeSpan.FromSeconds(10)), ct);

            return location is null ? null : (location.Latitude, location.Longitude);
        }
        catch (Exception ex) when (ex is FeatureNotSupportedException or FeatureNotEnabledException or PermissionException)
        {
            return null;
        }
    }
}
