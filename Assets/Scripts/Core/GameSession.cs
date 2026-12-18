using System;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 4.1 - Oyuncunun projesi: serbest metin (isim + açıklama) + 3 çekirdek etiket.
    /// Etiketler bir sonraki adımda (CORE TAGS) doldurulacak.
    /// </summary>
    [Serializable]
    public sealed class ProjectProfile
    {
        public string Name = "";
        public string Description = "";
        public string Sector = "";          // Sağlık, IoT, Finans, Oyun/Eğlence
        public string HardwareModule = "";  // Sensör Kartı, Güç Regülatörü, Kablosuz Alıcı
        public string SoftwareCore = "";    // Veri İşleme, Otomasyon, Bulut API
        public string CreatedAtUtc = "";
    }

    /// <summary>Sahneler arası taşınan oyun oturumu verisi (PlayerPrefs'e JSON olarak kaydedilir).</summary>
    public static class GameSession
    {
        const string KProject = "fityc_project";

        static ProjectProfile _project;

        /// <summary>Kurulum ekranında yazılan ama henüz onaylanmamış metinler (sadece bellekte).</summary>
        public static string DraftName = "";
        public static string DraftDescription = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _project = null;
            DraftName = "";
            DraftDescription = "";
        }

        public static ProjectProfile Project
        {
            get
            {
                if (_project == null) _project = Load();
                return _project;
            }
        }

        public static bool HasProject { get { return !string.IsNullOrEmpty(Project.Name); } }

        public static ProjectProfile StartNewProject(string name, string description)
        {
            _project = new ProjectProfile
            {
                Name = name,
                Description = description,
                CreatedAtUtc = DateTime.UtcNow.ToString("o")
            };
            Save();
            return _project;
        }

        public static void ClearDraft()
        {
            DraftName = "";
            DraftDescription = "";
        }

        public static void Save()
        {
            PlayerPrefs.SetString(KProject, JsonUtility.ToJson(Project));
            PlayerPrefs.Save();
        }

        static ProjectProfile Load()
        {
            string json = PlayerPrefs.GetString(KProject, "");
            if (string.IsNullOrEmpty(json)) return new ProjectProfile();
            try { return JsonUtility.FromJson<ProjectProfile>(json) ?? new ProjectProfile(); }
            catch (Exception) { return new ProjectProfile(); }
        }
    }
}
