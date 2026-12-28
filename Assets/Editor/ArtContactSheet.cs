using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// v8 verification (5.7): Tools > 60s of Fun > Art > Build Before-After Contact Sheet.
    /// Pairs every PNG in Recordings/ArtRework/00_Before/Review with the same file in 99_After/Review and writes a
    /// grid (before | after per row, two pairs per row) to Recordings/ArtRework/contact_sheet_before_after.png.
    /// </summary>
    public static class ArtContactSheet
    {
        public const string Before = "Recordings/ArtRework/00_Before/Review";
        public const string After = "Recordings/ArtRework/99_After/Review";
        public const string Out = "Recordings/ArtRework/contact_sheet_before_after.png";
        const int CellW = 480, CellH = 270, Pad = 6, PairsPerRow = 2;

        [MenuItem("Tools/60s of Fun/Art/Build Before-After Contact Sheet", priority = 42)]
        public static void BuildMenu() => Build();

        public static string Build()
        {
            if (!Directory.Exists(Before) || !Directory.Exists(After)) { Debug.LogWarning("[ArtContactSheet] missing " + Before + " or " + After); return null; }
            var names = Directory.GetFiles(Before, "*.png").Select(Path.GetFileName).Where(n => File.Exists(Path.Combine(After, n))).OrderBy(n => n).ToArray();
            if (names.Length == 0) { Debug.LogWarning("[ArtContactSheet] no matching pairs"); return null; }
            int rows = Mathf.CeilToInt(names.Length / (float)PairsPerRow);
            int W = PairsPerRow * (2 * CellW + Pad) + Pad * 3, H = rows * (CellH + Pad) + Pad;
            var sheet = new Texture2D(W, H, TextureFormat.RGB24, false);
            var bg = Enumerable.Repeat(new Color32(28, 24, 30, 255), W * H).ToArray();
            sheet.SetPixels32(bg);
            for (int i = 0; i < names.Length; i++)
            {
                int row = i / PairsPerRow, col = i % PairsPerRow;
                int x0 = Pad * 2 + col * (2 * CellW + Pad * 2), y0 = H - (row + 1) * (CellH + Pad);
                Blit(sheet, Path.Combine(Before, names[i]), x0, y0);
                Blit(sheet, Path.Combine(After, names[i]), x0 + CellW + 2, y0);
            }
            sheet.Apply();
            File.WriteAllBytes(Out, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Debug.Log("[ArtContactSheet] " + names.Length + " pairs -> " + Out);
            return Out;
        }

        static void Blit(Texture2D dst, string path, int x, int y)
        {
            var src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes(path));
            var rt = RenderTexture.GetTemporary(CellW, CellH, 0);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var cell = new Texture2D(CellW, CellH, TextureFormat.RGB24, false);
            cell.ReadPixels(new Rect(0, 0, CellW, CellH), 0, 0);
            cell.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            dst.SetPixels(x, y, CellW, CellH, cell.GetPixels());
            Object.DestroyImmediate(src); Object.DestroyImmediate(cell);
        }
    }
}
