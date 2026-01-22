using System.Runtime.InteropServices;

namespace DataGateTunManager;

public sealed class WintunApi
{
    private readonly ILogger _logger;
    private readonly string _dllPath;

    private nint _lib;

    private WintunCreateAdapterDelegate? _createAdapter;
    private WintunOpenAdapterDelegate? _openAdapter;
    private WintunCloseAdapterDelegate? _closeAdapter;

    public WintunApi(ILogger logger, string dllPath)
    {
        _logger = logger;
        _dllPath = dllPath;
    }

    public bool IsAvailable() => File.Exists(_dllPath);

    public Enums.ExitCode TryLoad()
    {
        if (!File.Exists(_dllPath))
            return Enums.ExitCode.DependencyMissing;

        try
        {
            _lib = NativeLibrary.Load(_dllPath);

            _createAdapter = GetDelegate<WintunCreateAdapterDelegate>("WintunCreateAdapter");
            _openAdapter = GetDelegate<WintunOpenAdapterDelegate>("WintunOpenAdapter");
            _closeAdapter = GetDelegate<WintunCloseAdapterDelegate>("WintunCloseAdapter");

            return Enums.ExitCode.Ok;
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to load wintun.dll: {ex.Message}");
            Unload();
            return Enums.ExitCode.DependencyMissing;
        }
    }

    public void Unload()
    {
        if (_lib != nint.Zero)
        {
            try { NativeLibrary.Free(_lib); } catch { }
            _lib = nint.Zero;
        }

        _createAdapter = null;
        _openAdapter = null;
        _closeAdapter = null;
    }

    public unsafe nint CreateAdapter(string name, string tunnelType, Guid? requestedGuid)
    {
        EnsureLoaded();

        if (requestedGuid is null)
            return _createAdapter!(name, tunnelType, nint.Zero);

        var g = requestedGuid.Value;
        return _createAdapter!(name, tunnelType, (nint)(&g));
    }

    public nint OpenAdapter(string name)
    {
        EnsureLoaded();
        return _openAdapter!(name);
    }

    public void CloseAdapter(nint adapter)
    {
        EnsureLoaded();
        if (adapter != nint.Zero)
            _closeAdapter!(adapter);
    }

    private void EnsureLoaded()
    {
        if (_lib == nint.Zero || _createAdapter is null || _openAdapter is null || _closeAdapter is null)
            throw new InvalidOperationException("Wintun API is not loaded.");
    }

    private T GetDelegate<T>(string export) where T : Delegate
    {
        var p = NativeLibrary.GetExport(_lib, export);
        return Marshal.GetDelegateForFunctionPointer<T>(p);
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Unicode)]
    private delegate nint WintunCreateAdapterDelegate(
        string name,
        string tunnelType,
        nint requestedGuid);

    [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Unicode)]
    private delegate nint WintunOpenAdapterDelegate(string name);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void WintunCloseAdapterDelegate(nint adapter);
}
