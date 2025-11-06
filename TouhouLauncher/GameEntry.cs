using System;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

namespace TouhouLauncher
{
    public class GameEntry
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string ExeFile { get; set; }

        [JsonIgnore]
        public string CoverImage
        {
            get
            {
                if (string.IsNullOrEmpty(Path) || !Directory.Exists(Path))
                    return null;

                string[] candidates = { "cover.jpg", "cover.png", "title.jpg", "title.png" };
                foreach (var f in candidates)
                {
                    string full = System.IO.Path.Combine(Path, f);
                    if (File.Exists(full))
                        return full;
                }

                var firstImg = Directory.GetFiles(Path, "*.jpg").Concat(Directory.GetFiles(Path, "*.png")).FirstOrDefault();
                return firstImg;
            }
        }
    }
}
