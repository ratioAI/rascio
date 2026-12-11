using Android.App;
using Android.Runtime;

namespace Rascio.App;

#if DEBUG
// Debug-Builds duerfen per http mit einer lokalen API im WLAN sprechen, Release-Builds nur per https.
[Application(UsesCleartextTraffic = true)]
#else
[Application]
#endif
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
