using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

internal static class BundledWebView
{
    private static readonly Dictionary<string, Assembly> libraries = new Dictionary<string, Assembly>();

    [STAThread]
    private static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += ResolveLibrary;
        try
        {
            ConfigureLoader();
        }
        catch (Exception ex)
        {
            MessageBox.Show("无法初始化网页组件：" + ex.Message, "轻听", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        MusicApp.RunPlayer(args);
    }

    private static Assembly ResolveLibrary(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        if (name != "Microsoft.Web.WebView2.Core" && name != "Microsoft.Web.WebView2.WinForms") return null;
        lock (libraries)
        {
            Assembly library;
            if (!libraries.TryGetValue(name, out library))
            {
                library = Assembly.Load(ReadResource(name + ".dll"));
                libraries.Add(name, library);
            }
            return library;
        }
    }

    private static byte[] ReadResource(string name)
    {
        using (var input = typeof(BundledWebView).Assembly.GetManifestResourceStream(name))
        using (var output = new MemoryStream())
        {
            if (input == null) throw new InvalidDataException("缺少内置组件 " + name);
            input.CopyTo(output);
            return output.ToArray();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ConfigureLoader()
    {
        const string name = "WebView2Loader.dll";
        byte[] bytes = ReadResource(name);
        using (var sha = SHA256.Create())
        {
            string digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                      "CloudMusicLite", "Runtime", digest);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            if (!Matches(path, sha, digest))
            {
                string temp = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    File.WriteAllBytes(temp, bytes);
                    try
                    {
                        if (File.Exists(path)) File.Replace(temp, path, null);
                        else File.Move(temp, path);
                    }
                    catch (IOException)
                    {
                        if (!Matches(path, sha, digest)) throw;
                    }
                }
                finally { File.Delete(temp); }
            }
            CoreWebView2Environment.SetLoaderDllFolderPath(dir);
        }
    }

    private static bool Matches(string path, HashAlgorithm sha, string digest)
    {
        if (!File.Exists(path)) return false;
        using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") == digest;
    }
}
