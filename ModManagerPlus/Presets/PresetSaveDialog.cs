using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ModManagerPlus
{
    internal static class PresetSaveDialog
    {
        private const int MaxPathLength = 32768;

        // Native Windows dialogs avoid requiring WinForms DLLs in Unity.
        public static string? ChooseFile(string suggestedFileName, string initialDirectory)
        {
            return ChooseFile(suggestedFileName, initialDirectory, save: true);
        }

        public static string? ChooseImportFile(string initialDirectory)
        {
            return ChooseFile(string.Empty, initialDirectory, save: false);
        }

        private static string? ChooseFile(string suggestedFileName, string initialDirectory, bool save)
        {
            using var process = Process.GetCurrentProcess();
            var fileBuffer = new char[MaxPathLength];
            suggestedFileName.CopyTo(0, fileBuffer, 0, Math.Min(suggestedFileName.Length, MaxPathLength - 1));
            IntPtr filePointer = Marshal.AllocHGlobal(MaxPathLength * sizeof(char));
            try
            {
                Marshal.Copy(fileBuffer, 0, filePointer, fileBuffer.Length);
                var dialog = new OpenFileName
                {
                    StructureSize = Marshal.SizeOf<OpenFileName>(),
                    Owner = process.MainWindowHandle,
                    Filter = UiText.Text("PresetINIFileFilter") + "\0*.ini\0\0",
                    FilterIndex = 1,
                    File = filePointer,
                    MaxFile = MaxPathLength,
                    InitialDirectory = initialDirectory,
                    Title = save ? UiText.Text("ExportPreset") : UiText.Text("ImportPreset"),
                    DefaultExtension = "ini",
                    // NoChangeDir | PathMustExist | Explorer, plus OverwritePrompt for save / FileMustExist for open.
                    Flags = 0x00000008 | 0x00000800 | 0x00080000 | (save ? 0x00000002 : 0x00001000)
                };

                bool selected = save ? GetSaveFileName(ref dialog) : GetOpenFileName(ref dialog);
                if (selected)
                    return Marshal.PtrToStringUni(filePointer);

                int error = CommDlgExtendedError();
                if (error != 0)
                    throw new InvalidOperationException(UiText.Format("PresetFileDialogFailedWindowsError0x", error.ToString("X")));
                return null;
            }
            finally
            {
                Marshal.FreeHGlobal(filePointer);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int StructureSize;
            public IntPtr Owner;
            public IntPtr Instance;
            [MarshalAs(UnmanagedType.LPWStr)] public string Filter;
            public IntPtr CustomFilter;
            public int MaxCustomFilter;
            public int FilterIndex;
            public IntPtr File;
            public int MaxFile;
            public IntPtr FileTitle;
            public int MaxFileTitle;
            [MarshalAs(UnmanagedType.LPWStr)] public string InitialDirectory;
            [MarshalAs(UnmanagedType.LPWStr)] public string Title;
            public int Flags;
            public short FileOffset;
            public short FileExtension;
            [MarshalAs(UnmanagedType.LPWStr)] public string DefaultExtension;
            public IntPtr CustomData;
            public IntPtr Hook;
            public IntPtr TemplateName;
            public IntPtr Reserved;
            public int ReservedValue;
            public int FlagsEx;
        }

        [DllImport("comdlg32.dll", EntryPoint = "GetSaveFileNameW", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSaveFileName(ref OpenFileName dialog);

        [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileName(ref OpenFileName dialog);

        [DllImport("comdlg32.dll")]
        private static extern int CommDlgExtendedError();
    }
}
