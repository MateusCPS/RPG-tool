using System;
using System.IO;
public class SafeFile
{
    public static string TempPath(string path) => path + ".tmp";
    public static string BackupPath(string path) => path + ".bak";

    // check recebe o que foi relido do disco e lança exceção se não servir.
    public static void Write(string path, byte[] bytes, Action<byte[]> check)
    {
        string temp = TempPath(path);
        try
        {
            File.WriteAllBytes(temp, bytes);
            check(File.ReadAllBytes(temp));
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);   // nada pela metade fica para trás
            throw;
        }

        if (File.Exists(path))
        {
            File.Copy(path, BackupPath(path), true);
            File.Delete(path);
        }
        File.Move(temp, path);
    }
}
