// Kucuk QR uretici: byte modu, hata duzeltme M, surum 1-10
using System;
using System.Collections.Generic;
using System.Text;

public static class Qr
{
    static readonly int[] Toplam = { 26, 44, 70, 100, 134, 172, 196, 242, 292, 346 };
    static readonly int[] EccBlok = { 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
    static readonly int[] Blok = { 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
    static readonly int[][] Hiza = {
        new int[0], new[]{6,18}, new[]{6,22}, new[]{6,26}, new[]{6,30}, new[]{6,34},
        new[]{6,22,38}, new[]{6,24,42}, new[]{6,26,46}, new[]{6,28,50} };

    static int Carp(int x, int y)
    {
        int z = 0;
        for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; }
        return z & 0xFF;
    }

    static byte[] Ecc(byte[] veri, int n)
    {
        var bolen = new byte[n]; bolen[n - 1] = 1; int kok = 1;
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++) { bolen[j] = (byte)Carp(bolen[j], kok); if (j + 1 < n) bolen[j] ^= bolen[j + 1]; }
            kok = Carp(kok, 2);
        }
        var kalan = new byte[n];
        foreach (byte b in veri)
        {
            int f = b ^ kalan[0];
            Array.Copy(kalan, 1, kalan, 0, n - 1); kalan[n - 1] = 0;
            for (int i = 0; i < n; i++) kalan[i] ^= (byte)Carp(bolen[i], f);
        }
        return kalan;
    }

    public static bool[,] Uret(string metin)
    {
        byte[] d = Encoding.UTF8.GetBytes(metin);
        int v = 0, kap = 0;
        for (v = 1; v <= 10; v++)
        {
            kap = Toplam[v - 1] - EccBlok[v - 1] * Blok[v - 1];
            int bas = 4 + (v < 10 ? 8 : 16);
            if (d.Length * 8 + bas <= kap * 8) break;
        }
        if (v > 10) return null;

        var bit = new List<int>();
        Action<int, int> ekle = (deger, adet) => { for (int i = adet - 1; i >= 0; i--) bit.Add((deger >> i) & 1); };
        ekle(4, 4); ekle(d.Length, v < 10 ? 8 : 16);
        foreach (byte b in d) ekle(b, 8);
        ekle(0, Math.Min(4, kap * 8 - bit.Count));
        while (bit.Count % 8 != 0) bit.Add(0);
        for (int dolgu = 0xEC; bit.Count < kap * 8; dolgu ^= 0xEC ^ 0x11) ekle(dolgu, 8);
        var veri = new byte[kap];
        for (int i = 0; i < bit.Count; i++) veri[i / 8] |= (byte)(bit[i] << (7 - i % 8));

        int nb = Blok[v - 1], ne = EccBlok[v - 1], kisaAdet = nb - Toplam[v - 1] % nb, kisaVeri = Toplam[v - 1] / nb - ne;
        var bloklar = new List<byte[]>(); var eccler = new List<byte[]>();
        for (int i = 0, k = 0; i < nb; i++)
        {
            var p = new byte[kisaVeri + (i < kisaAdet ? 0 : 1)];
            Array.Copy(veri, k, p, 0, p.Length); k += p.Length;
            bloklar.Add(p); eccler.Add(Ecc(p, ne));
        }
        var son = new List<byte>();
        for (int i = 0; i <= kisaVeri; i++) foreach (var p in bloklar) if (i < p.Length) son.Add(p[i]);
        for (int i = 0; i < ne; i++) foreach (var e in eccler) son.Add(e[i]);

        int n = v * 4 + 17;
        var m = new bool[n, n]; var sabit = new bool[n, n];   // [satir, sutun]
        Action<int, int, bool> koy = (x, y, koyu) => { m[y, x] = koyu; sabit[y, x] = true; };
        for (int i = 0; i < n; i++) { koy(6, i, i % 2 == 0); koy(i, 6, i % 2 == 0); }
        foreach (var k in new[] { new[] { 3, 3 }, new[] { n - 4, 3 }, new[] { 3, n - 4 } })
            for (int dy = -4; dy <= 4; dy++) for (int dx = -4; dx <= 4; dx++)
            {
                int x = k[0] + dx, y = k[1] + dy, u = Math.Max(Math.Abs(dx), Math.Abs(dy));
                if (x >= 0 && x < n && y >= 0 && y < n) koy(x, y, u != 2 && u != 4);
            }
        var h = Hiza[v - 1];
        for (int i = 0; i < h.Length; i++) for (int j = 0; j < h.Length; j++)
        {
            if ((i == 0 && j == 0) || (i == 0 && j == h.Length - 1) || (i == h.Length - 1 && j == 0)) continue;
            for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                koy(h[i] + dx, h[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
        }
        Action<int> bicim = mask =>
        {
            int data = mask; int rem = data;   // M = 00
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int f = ((data << 10) | rem) ^ 0x5412;
            Func<int, bool> g = i => ((f >> i) & 1) != 0;
            for (int i = 0; i <= 5; i++) koy(8, i, g(i));
            koy(8, 7, g(6)); koy(8, 8, g(7)); koy(7, 8, g(8));
            for (int i = 9; i < 15; i++) koy(14 - i, 8, g(i));
            for (int i = 0; i < 8; i++) koy(n - 1 - i, 8, g(i));
            for (int i = 8; i < 15; i++) koy(8, n - 15 + i, g(i));
            koy(8, n - 8, true);
        };
        bicim(0);
        if (v >= 7)
        {
            int rem = v;
            for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
            int bits = (v << 12) | rem;
            for (int i = 0; i < 18; i++)
            {
                bool k = ((bits >> i) & 1) != 0; int a = n - 11 + i % 3, b = i / 3;
                koy(a, b, k); koy(b, a, k);
            }
        }
        int idx = 0;
        for (int sag = n - 1; sag >= 1; sag -= 2)
        {
            if (sag == 6) sag = 5;
            for (int dikey = 0; dikey < n; dikey++)
                for (int j = 0; j < 2; j++)
                {
                    int x = sag - j; bool yukari = ((sag + 1) & 2) == 0; int y = yukari ? n - 1 - dikey : dikey;
                    if (!sabit[y, x] && idx < son.Count * 8) { m[y, x] = ((son[idx >> 3] >> (7 - (idx & 7))) & 1) != 0; idx++; }
                }
        }
        Action<int> maske = mask =>
        {
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                bool t;
                switch (mask)
                {
                    case 0: t = (x + y) % 2 == 0; break;
                    case 1: t = y % 2 == 0; break;
                    case 2: t = x % 3 == 0; break;
                    case 3: t = (x + y) % 3 == 0; break;
                    case 4: t = (x / 3 + y / 2) % 2 == 0; break;
                    case 5: t = x * y % 2 + x * y % 3 == 0; break;
                    case 6: t = (x * y % 2 + x * y % 3) % 2 == 0; break;
                    default: t = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                }
                if (t && !sabit[y, x]) m[y, x] = !m[y, x];
            }
        };
        int enIyi = 0, enAz = int.MaxValue;
        for (int k = 0; k < 8; k++)
        {
            maske(k); bicim(k);
            int ceza = 0, koyuAdet = 0;
            for (int a = 0; a < n; a++)
            {
                int s1 = 1, s2 = 1;
                for (int b = 1; b < n; b++)
                {
                    s1 = m[a, b] == m[a, b - 1] ? s1 + 1 : 1; if (s1 == 5) ceza += 3; else if (s1 > 5) ceza++;
                    s2 = m[b, a] == m[b - 1, a] ? s2 + 1 : 1; if (s2 == 5) ceza += 3; else if (s2 > 5) ceza++;
                }
            }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                if (m[y, x]) koyuAdet++;
                if (x + 1 < n && y + 1 < n && m[y, x] == m[y, x + 1] && m[y, x] == m[y + 1, x] && m[y, x] == m[y + 1, x + 1]) ceza += 3;
            }
            ceza += Math.Abs(koyuAdet * 20 - n * n * 10) / (n * n) * 10;
            if (ceza < enAz) { enAz = ceza; enIyi = k; }
            maske(k);
        }
        maske(enIyi); bicim(enIyi);
        return m;
    }

    public static string WifiMetni(string ad, string sifre)
    {
        Func<string, string> k = s => s.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace(":", "\\:").Replace("\"", "\\\"");
        return sifre == null ? "WIFI:T:nopass;S:" + k(ad) + ";;" : "WIFI:T:WPA;S:" + k(ad) + ";P:" + k(sifre) + ";;";
    }
}
