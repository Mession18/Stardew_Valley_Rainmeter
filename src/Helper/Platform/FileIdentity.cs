// Persistent read-only file identity. No disk scans, watchers, elevation, or source writes.
using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

public class FileIdentity9
{
    public string volume, root, fileId;
    public uint serial;
    public long created;
    public bool directory;
}

static class FileIdentityApi9
{
    [StructLayout(LayoutKind.Sequential)]
    struct FileTime
    {
        public uint low, high;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Info
    {
        public uint attributes;
        public FileTime creation, access, write;
        public uint serial, sizeHigh, sizeLow, links, idHigh, idLow;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct IdDescriptor
    {
        public uint size, type;
        public ulong id, padding;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetFileInformationByHandle(SafeFileHandle file, out Info info);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern SafeFileHandle OpenFileById(SafeFileHandle hint, ref IdDescriptor id, uint access, uint share, IntPtr security, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle file, StringBuilder name, uint size, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetVolumePathName(string path, StringBuilder volume, uint size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetVolumeNameForVolumeMountPoint(string path, StringBuilder volume, uint size);
    static SafeFileHandle Open(string path)
    {
        return CreateFile(path, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero);
    }

    static long Created(Info i)
    {
        return ((long)i.creation.high << 32) | i.creation.low;
    }

    static string Id(Info i)
    {
        return (((ulong)i.idHigh << 32) | i.idLow).ToString("X16");
    }

    public static FileIdentity9 Capture(string path)
    {
        try
        {
            // Network shares and virtual cloud providers can refuse file-ID opens; paths still work.
            if (String.IsNullOrEmpty(path) || path.StartsWith("\\\\"))
                return null;
            using (var h = Open(path))
            {
                Info i;
                if (h.IsInvalid || !GetFileInformationByHandle(h, out i))
                    return null;
                var root = new StringBuilder(1024);
                var volume = new StringBuilder(1024);
                if (!GetVolumePathName(path, root, 1024))
                    root.Append(Path.GetPathRoot(path));
                GetVolumeNameForVolumeMountPoint(root.ToString(), volume, 1024);
                return new FileIdentity9
                {
                    root = root.ToString(),
                    volume = volume.ToString(),
                    serial = i.serial,
                    fileId = Id(i),
                    created = Created(i),
                    directory = (i.attributes & 16) != 0
                };
            }
        }
        catch
        {
            return null;
        }
    }

    public static bool Same(FileIdentity9 a, FileIdentity9 b)
    {
        return a != null && b != null && a.serial == b.serial && a.fileId == b.fileId && a.created == b.created && a.directory == b.directory;
    }

    public static bool InRecycleBin(string path)
    {
        return !String.IsNullOrEmpty(path) && (path.IndexOf("\\$Recycle.Bin\\", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf("\\RECYCLER\\", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    public static string Find(FileIdentity9 identity)
    {
        if (identity == null)
            return null;
        foreach (var root in new[]
        {
            identity.volume,
            identity.root
        }

        )
        {
            if (String.IsNullOrEmpty(root))
                continue;
            try
            {
                using (var hint = Open(root))
                {
                    if (hint.IsInvalid)
                        continue;
                    ulong number;
                    if (!UInt64.TryParse(identity.fileId, System.Globalization.NumberStyles.HexNumber, null, out number))
                        return null;
                    var desc = new IdDescriptor
                    {
                        size = (uint)Marshal.SizeOf(typeof(IdDescriptor)),
                        type = 0,
                        id = number
                    };
                    using (var found = OpenFileById(hint, ref desc, 0, 7, IntPtr.Zero, 0x02000000))
                    {
                        Info i;
                        if (found.IsInvalid || !GetFileInformationByHandle(found, out i))
                            continue;
                        if (i.serial != identity.serial || Id(i) != identity.fileId || Created(i) != identity.created || ((i.attributes & 16) != 0) != identity.directory)
                            continue;
                        var text = new StringBuilder(32768);
                        uint length = GetFinalPathNameByHandle(found, text, 32768, 0);
                        if (length == 0 || length >= 32768)
                            continue;
                        string path = text.ToString();
                        if (path.StartsWith("\\\\?\\UNC\\"))
                            path = "\\\\" + path.Substring(8);
                        else if (path.StartsWith("\\\\?\\"))
                            path = path.Substring(4);
                        if (!InRecycleBin(path) && (File.Exists(path) || Directory.Exists(path)))
                            return path;
                    }
                }
            }
            catch
            {
            }
        }

        return null;
    }
}
