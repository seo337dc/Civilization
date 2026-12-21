using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Civ
{
    /// <summary>One page of the survivor's record: what was seen (a captured picture) and what was said.</summary>
    public class JournalEntry
    {
        public string id, title, place, time;
        public List<string> lines = new();
        public Texture2D picture;
        public string pictureFile;
    }

    /// <summary>The record ("기록"). Story scenes add a page with a screenshot of the moment and the lines spoken.
    /// Kept for the whole run (it carries from EP.0 into EP.1) and written to disk as records.json plus one PNG per
    /// page under persistentDataPath/Records, so the pages can be read outside the game too.</summary>
    public static class Journal
    {
        public static readonly List<JournalEntry> Entries = new();
        public static event Action<JournalEntry> Added;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Records");
        static bool cleared;

        public static bool Has(string id) => Entries.Exists(e => e.id == id);

        public static JournalEntry Add(string id, string title, string place, IEnumerable<string> lines, Texture2D picture)
        {
            var e = Entries.Find(x => x.id == id);
            if (e == null)
            {
                e = new JournalEntry { id = id };
                Entries.Add(e);
            }
            e.title = title;
            e.place = place;
            e.time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            e.lines = new List<string>(lines);
            e.picture = picture;
            Save(e);
            Added?.Invoke(e);
            return e;
        }

        /// <summary>Renders the camera into a texture: the 3D view only, without the HUD.</summary>
        public static Texture2D Capture(Camera cam, int w = 1280, int h = 720)
        {
            if (!cam) return null;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { name = "JournalShot", wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        public static string Plain(string s) => Regex.Replace(s ?? "", "<[^>]+>", "");

        [Serializable] class PageData { public string id, title, place, time, picture; public List<string> lines; }
        [Serializable] class BookData { public List<PageData> pages = new(); }

        static void Save(JournalEntry changed)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                if (!cleared)
                {
                    // a new run starts a new record
                    foreach (var f in Directory.GetFiles(Folder, "*.png")) File.Delete(f);
                    cleared = true;
                }
                if (changed.picture)
                {
                    changed.pictureFile = changed.id + ".png";
                    File.WriteAllBytes(Path.Combine(Folder, changed.pictureFile), changed.picture.EncodeToPNG());
                }
                var book = new BookData();
                foreach (var e in Entries)
                    book.pages.Add(new PageData
                    {
                        id = e.id, title = e.title, place = e.place, time = e.time, picture = e.pictureFile,
                        lines = e.lines.ConvertAll(Plain),
                    });
                File.WriteAllText(Path.Combine(Folder, "records.json"), JsonUtility.ToJson(book, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Civ] journal save failed: " + ex.Message);
            }
        }
    }
}
