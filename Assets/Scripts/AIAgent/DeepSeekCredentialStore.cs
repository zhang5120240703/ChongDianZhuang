using System;
using System.Runtime.InteropServices;
using UnityEngine;

internal static class DeepSeekCredentialStore
{
    private const string Target = "ChongDianZhuang/DeepSeek";
    private const uint Generic = 1;
    private const uint LocalMachine = 2;
    private const int NotFound = 1168;

    public static bool CanPersist =>
        Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer;

    public static string Read()
    {
        if (!CanPersist || !CredRead(Target, Generic, 0, out var pointer)) return null;
        try
        {
            var credential = Marshal.PtrToStructure<Credential>(pointer);
            if (credential.Blob == IntPtr.Zero || credential.BlobSize <= 0 ||
                credential.BlobSize > 1024 || credential.BlobSize % sizeof(char) != 0) return null;
            var value = Marshal.PtrToStringUni(credential.Blob, credential.BlobSize / sizeof(char));
            return DeepSeekDiagnosisClient.IsValidApiKey(value) ? value : null;
        }
        finally
        {
            CredFree(pointer);
        }
    }

    public static bool Save(string key)
    {
        var blob = Marshal.StringToHGlobalUni(key);
        try
        {
            var credential = new Credential
            {
                Type = Generic,
                TargetName = Target,
                BlobSize = key.Length * sizeof(char),
                Blob = blob,
                Persist = LocalMachine,
                UserName = "DeepSeek"
            };
            return CredWrite(ref credential, 0);
        }
        finally
        {
            Marshal.ZeroFreeGlobalAllocUnicode(blob);
        }
    }

    public static bool Delete() => CredDelete(Target, Generic, 0) || Marshal.GetLastWin32Error() == NotFound;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Credential
    {
        public uint Flags;
        public uint Type;
        public string TargetName;
        public IntPtr Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public int BlobSize;
        public IntPtr Blob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public IntPtr TargetAlias;
        public string UserName;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool CredWrite(ref Credential credential, uint flags);

    [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool CredDelete(string target, uint type, uint flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr credential);
}
