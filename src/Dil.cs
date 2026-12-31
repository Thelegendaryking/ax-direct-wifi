using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// Arayuz dili. Kaynak metin Turkce; dil.txt: tr|en|ru|de|es|ar
static class Dil
{
    public static readonly string[] Kodlar = { "tr", "en", "ru", "de", "es", "ar" };
    public static readonly string[] Adlar = { "Türkçe", "English", "Русский", "Deutsch", "Español", "العربية" };
    public static int Secili;

    static readonly Dictionary<string, string[]> tablo = new Dictionary<string, string[]>();
    static readonly List<string> parcalar = new List<string>();

    static Dil()
    {
        using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("dil.txt"), Encoding.UTF8))
            for (string l; (l = r.ReadLine()) != null; )
            {
                var p = l.Split('|');
                if (p.Length != 6) continue;
                tablo[p[0]] = p;
                if (p[0].Length >= 6) parcalar.Add(p[0]);
            }
        parcalar.Sort((a, b) => b.Length.CompareTo(a.Length));
    }

    public static string C(string s)
    {
        if (Secili == 0 || string.IsNullOrEmpty(s)) return s;
        string[] p;
        if (tablo.TryGetValue(s, out p)) return p[Secili];
        foreach (var k in parcalar)
            if (s.IndexOf(k, StringComparison.Ordinal) >= 0)
            {
                string yeni = tablo[k][Secili];
                string on = char.IsLetter(k[0]) ? @"(?<!\p{L})" : "", arka = char.IsLetter(k[k.Length - 1]) ? @"(?!\p{L})" : "";
                s = Regex.Replace(s, on + Regex.Escape(k) + arka, m => yeni);
            }
        return s.Replace("/sn", "/s");
    }

    class Iz { public string Kaynak, Gorunen; }
    static readonly ConditionalWeakTable<DependencyObject, Iz> izler = new ConditionalWeakTable<DependencyObject, Iz>();

    // Kod yeni Turkce metin yazdiysa onu kaynak al; dil degisince kaynaktan yeniden cevir
    static void Uygula(DependencyObject o, string simdi, Action<string> yaz)
    {
        var iz = izler.GetOrCreateValue(o);
        if (simdi != iz.Gorunen) iz.Kaynak = simdi;
        iz.Gorunen = C(iz.Kaynak);
        if (iz.Gorunen != simdi) yaz(iz.Gorunen);
    }

    public static void Gez(DependencyObject o)
    {
        if (o == null || o is TextBox) return;
        var icerik = o as ContentControl;
        var yazi = o as TextBlock;
        if (icerik != null && icerik.Content is string) Uygula(o, (string)icerik.Content, x => icerik.Content = x);
        else if (yazi != null && !(yazi.TemplatedParent is ContentPresenter) && !(VisualTreeHelper.GetParent(yazi) is ContentPresenter))
            Uygula(o, yazi.Text, x => yazi.Text = x);
        if (o is Visual)
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) Gez(VisualTreeHelper.GetChild(o, i));
    }
}
