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
        const string KCompany = "fityc_company";
        const string KHasSave = "fityc_has_save";   // ana menüdeki CONTINUE bunu okur

        static CompanyRuntimeState _company;

        static ProjectProfile _project;

        /// <summary>Kurulum ekranında yazılan ama henüz onaylanmamış metinler (sadece bellekte).</summary>
        public static string DraftName = "";
        public static string DraftDescription = "";
        public static string DraftSector = "";
        public static string DraftHardware = "";
        public static string DraftSoftware = "";
        public static string DraftDifficulty = "NORMAL";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _project = null;
            _company = null;
            ClearDraft();
        }

        public static ProjectProfile Project
        {
            get
            {
                if (_project == null) _project = Load();
                return _project;
            }
        }

        /// <summary>Şirketin çalışma zamanı durumu. Kayıt yoksa ayarlardaki başlangıç değerleriyle oluşturulur.</summary>
        public static CompanyRuntimeState Company
        {
            get
            {
                if (_company == null) _company = LoadCompany() ?? CompanySimulation.CreateStart(EconomyConfigSO.Active);
                return _company;
            }
        }

        
public static bool HasProject { get { return !string.IsNullOrEmpty(Project.Name); } }

        /// <summary>Projenin etiketlerine göre bulmaca isim sözlüğü.</summary>
        public static PuzzleLexicon Lexicon { get { return ProjectTags.Lexicon(Project); } }

        public static ProjectProfile StartNewProject(string name, string description,
                                                     string sector, string hardware, string software)
        {
            return StartNewProject(name, description, sector, hardware, software, Difficulty.Normal);
        }

        public static ProjectProfile StartNewProject(string name, string description,
                                                     string sector, string hardware, string software, int difficulty)
        {
            _project = new ProjectProfile
            {
                Name = name,
                Description = description,
                Sector = sector ?? "",
                HardwareModule = hardware ?? "",
                SoftwareCore = software ?? "",
                CreatedAtUtc = DateTime.UtcNow.ToString("o")
            };
            _company = CompanySimulation.CreateStart(EconomyConfigSO.Active, difficulty);
            Save();
            SaveCompany();
            PlayerPrefs.SetInt(KHasSave, 1);
            PlayerPrefs.Save();
            return _project;
        }

        public static void ClearDraft()
        {
            DraftName = "";
            DraftDescription = "";
            DraftSector = "";
            DraftHardware = "";
            DraftSoftware = "";
            DraftDifficulty = "NORMAL";
        }

        public static void Save()
        {
            PlayerPrefs.SetString(KProject, JsonUtility.ToJson(Project));
            PlayerPrefs.Save();
        }

        public static void SaveCompany()
        {
            PlayerPrefs.SetString(KCompany, JsonUtility.ToJson(Company));
            PlayerPrefs.Save();
        }

        static CompanyRuntimeState LoadCompany()
        {
            string json = PlayerPrefs.GetString(KCompany, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<CompanyRuntimeState>(json); }
            catch (Exception) { return null; }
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
