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
    private WintunDeleteDriverDelegate? _deleteDriver;
    private WintunGetRunningDriverVersionDelegate? _getRunningDriverVersion;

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
            _deleteDriver = GetDelegate<WintunDeleteDriverDelegate>("WintunDeleteDriver");
            _getRunningDriverVersion = GetDelegate<WintunGetRunningDriverVersionDelegate>("WintunGetRunningDriverVersion");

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
        _deleteDriver = null;
        _getRunningDriverVersion = null;
    }

    public nint OpenAdapter(string name, out int win32Error)
    {
        EnsureLoaded();

        win32Error = 0;
        var h = _openAdapter!(name);

        if (h == nint.Zero)
            win32Error = Marshal.GetLastWin32Error();

        return h;
    }

    public nint CreateAdapter(string name, string tunnelType, Guid? requestedGuid, out int win32Error)
    {
        EnsureLoaded();

        win32Error = 0;

        nint guidPtr = nint.Zero;
        try
        {
            if (requestedGuid is not null)
            {
                guidPtr = Marshal.AllocHGlobal(Marshal.SizeOf<Guid>());
                Marshal.StructureToPtr(requestedGuid.Value, guidPtr, false);
            }

            var h = _createAdapter!(name, tunnelType, guidPtr);

            if (h == nint.Zero)
                win32Error = Marshal.GetLastWin32Error();

            return h;
        }
        finally
        {
            if (guidPtr != nint.Zero)
                Marshal.FreeHGlobal(guidPtr);
        }
    }

    public void CloseAdapter(nint adapter)
    {
        EnsureLoaded();

        if (adapter != nint.Zero)
            _closeAdapter!(adapter);
    }

    public bool DeleteDriver(out int win32Error)
    {
        EnsureLoaded();

        win32Error = 0;
        var ok = _deleteDriver!();

        if (!ok)
            win32Error = Marshal.GetLastWin32Error();

        return ok;
    }

    public uint GetRunningDriverVersion(out int win32Error)
    {
        EnsureLoaded();

        win32Error = 0;
        var v = _getRunningDriverVersion!();

        if (v == 0)
            win32Error = Marshal.GetLastWin32Error();

        return v;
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

    // NOTE: Use Winapi and SetLastError=true to read GetLastError via Marshal.GetLastWin32Error()
    [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Unicode, SetLastError = true)]
    private delegate nint WintunCreateAdapterDelegate(string name, string tunnelType, nint requestedGuid);

    [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Unicode, SetLastError = true)]
    private delegate nint WintunOpenAdapterDelegate(string name);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void WintunCloseAdapterDelegate(nint adapter);

    [UnmanagedFunctionPointer(CallingConvention.Winapi, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool WintunDeleteDriverDelegate();

    [UnmanagedFunctionPointer(CallingConvention.Winapi, SetLastError = true)]
    private delegate uint WintunGetRunningDriverVersionDelegate();
}
