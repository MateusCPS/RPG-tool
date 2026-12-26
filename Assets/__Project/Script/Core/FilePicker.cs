using System;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using AOT;
#endif

public static class FilePicker
{
    const string ImageLabel = "Imagens";
    const string ImageExtensions = "png,jpg,jpeg";
    const string ImageAccept = "image/png,image/jpeg";
    const string TableLabel = "Mesa";
    const string TableExtensions = "mesa";
    const string TableAccept = ".mesa";
    const string SheetLabel = "Ficha";
    const string SheetExtensions = "ficha";
    const string SheetAccept = ".ficha";

    public static void PickImage(Action<byte[], string> onPicked) =>
        Pick("Escolher imagem", ImageLabel, ImageExtensions, ImageAccept, onPicked);

    public static void PickTable(Action<byte[], string> onPicked) =>
        Pick("Importar mesa", TableLabel, TableExtensions, TableAccept, onPicked);

    public static void PickSheet(Action<byte[], string> onPicked) =>
        Pick("Importar ficha", SheetLabel, SheetExtensions, SheetAccept, onPicked);

    public static bool SaveTable(byte[] bytes, string fileName) =>
        Save("Exportar mesa", TableLabel, TableExtensions, bytes, fileName);

    public static bool SaveSheet(byte[] bytes, string fileName) =>
        Save("Exportar ficha", SheetLabel, SheetExtensions, bytes, fileName);

    static bool Save(string title, string label, string extensions, byte[] bytes, string fileName)
    {
#if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.SaveFilePanel(title, "", Path.GetFileNameWithoutExtension(fileName), extensions);
        return Write(path, bytes);
#elif UNITY_STANDALONE_WIN
        return Write(WindowsFileDialog.SaveFile(title, label, extensions, fileName), bytes);
#elif UNITY_WEBGL
        FilePicker_Download(fileName, bytes, bytes.Length);
        return true;
#else
        return false;
#endif
    }

    static void Pick(string title, string label, string extensions, string accept, Action<byte[], string> onPicked)
    {
#if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.OpenFilePanelWithFilters(title, "", new[] { label, extensions });
        Deliver(path, onPicked);
#elif UNITY_STANDALONE_WIN
        Deliver(WindowsFileDialog.OpenFile(title, label, extensions), onPicked);
#elif UNITY_WEBGL
        pending = onPicked;
        FilePicker_Open(accept, OnBrowserPicked);
#else
        onPicked(null, null);
#endif
    }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    static void Deliver(string path, Action<byte[], string> onPicked)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            onPicked(null, null);
            return;
        }

        onPicked(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path));
    }

    static bool Write(string path, byte[] bytes)
    {
        if (string.IsNullOrEmpty(path)) return false;
        File.WriteAllBytes(path, bytes);
        return true;
    }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
    delegate void PickedCallback(IntPtr data, int length, IntPtr name);

    static Action<byte[], string> pending;

    [DllImport("__Internal")]
    static extern void FilePicker_Open(string accept, PickedCallback callback);

    [DllImport("__Internal")]
    static extern void FilePicker_Download(string fileName, byte[] data, int length);

    [MonoPInvokeCallback(typeof(PickedCallback))]
    static void OnBrowserPicked(IntPtr data, int length, IntPtr name)
    {
        Action<byte[], string> callback = pending;
        pending = null;
        if (callback == null) return;

        if (data == IntPtr.Zero)
        {
            DeliverNextFrame(callback, null, null);
            return;
        }

        byte[] bytes = new byte[length];
        Marshal.Copy(data, bytes, 0, length);
        string fileName = Path.GetFileNameWithoutExtension(Marshal.PtrToStringUTF8(name));
        DeliverNextFrame(callback, bytes, fileName);
    }

    static async void DeliverNextFrame(Action<byte[], string> callback, byte[] bytes, string fileName)
    {
        await Awaitable.NextFrameAsync();
        callback(bytes, fileName);
    }
#endif
}
