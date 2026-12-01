using ReflectionOfAmber.Scripts.Analytic;
using System;
using System.Collections.Generic;
using System.IO;
using ReflectionOfAmber.Scripts.GameModelBlock;
using ReflectionOfAmber.Scripts.GameScene.BgScreen;
using ReflectionOfAmber.Scripts.GlobalProject.Translator;
using ReflectionOfAmber.Scripts.Steam;
using UnityEngine;

namespace ReflectionOfAmber.Scripts.GlobalProject
 {
     public static class SaveService
     {
         private const string PROGRESS_KEY = "progress";
         private const string CHAPTER_NOTES_KEY = "chapter_notes";
         private const string SETTINGS_KEY = "settings";
         private const string STATUSES_KEY = "statuses";

#if STEAM_GAME
         public static SteamService SteamService { get; set; }
#endif
         public static void Init()
         {
             if (!ExistFile(SETTINGS_KEY))
             {
                 _settingFile = new SettingFile();

                 File.WriteAllText(Path(SETTINGS_KEY), JsonUtility.ToJson(_settingFile));
             }
             else
             {
                 _settingFile = JsonUtility.FromJson<SettingFile>(File.ReadAllText(Path(SETTINGS_KEY)));
             }
             
             if (!ExistFile(PROGRESS_KEY))
             {
                 _saveFile = new SaveFile();

                 File.WriteAllText(Path(PROGRESS_KEY), JsonUtility.ToJson(_saveFile));
             }
             else
             {
                 _saveFile = JsonUtility.FromJson<SaveFile>(File.ReadAllText(Path(PROGRESS_KEY)));
             }
             
             if (!ExistFile(CHAPTER_NOTES_KEY))
             {
                 _chapterNotesFile = new ChapterNotesFile();

                 File.WriteAllText(Path(CHAPTER_NOTES_KEY), JsonUtility.ToJson(_chapterNotesFile));
             }
             else
             {
                 _chapterNotesFile = JsonUtility.FromJson<ChapterNotesFile>(File.ReadAllText(Path(CHAPTER_NOTES_KEY)));
             }
             
             if (!ExistFile(STATUSES_KEY))
             {
                 _statusFlagFile = new StatusFlagFile
                 {
                     statuses = new int[Enum.GetNames(typeof(StatusEnum)).Length],
                     killersValue = new int[Enum.GetNames(typeof(KillerName)).Length],
                     countValue = new int[Enum.GetNames(typeof(CountType)).Length]
                 };

                 File.WriteAllText(Path(STATUSES_KEY), JsonUtility.ToJson(_statusFlagFile));
             }
             else
             {
                 _statusFlagFile = JsonUtility.FromJson<StatusFlagFile>(File.ReadAllText(Path(STATUSES_KEY)));
             }
         }

         private static StatusFlagFile _statusFlagFile;
         private static StatusFlagFile StatusFlagFile
         {
             get
             {
                 if (_statusFlagFile != null)
                 {
                     return _statusFlagFile;
                 }

                 if (!ExistFile(STATUSES_KEY))
                 {
                     _statusFlagFile = new StatusFlagFile
                     {
                         statuses = new int[Enum.GetNames(typeof(StatusEnum)).Length],
                         killersValue = new int[Enum.GetNames(typeof(KillerName)).Length],
                         countValue = new int[Enum.GetNames(typeof(CountType)).Length]
                     };

                     File.WriteAllText(Path(STATUSES_KEY), JsonUtility.ToJson(_statusFlagFile));
                 }
                 else
                 {
                     _statusFlagFile = JsonUtility.FromJson<StatusFlagFile>(File.ReadAllText(Path(STATUSES_KEY)));
                 }

                 return _statusFlagFile;
             }
         }
         
         private static SaveFile _saveFile;
         private static SaveFile SaveFile
         {
             get
             {
                 if (_saveFile != null)
                 {
                     return _saveFile;
                 }

                 if (!ExistFile(PROGRESS_KEY))
                 {
                     _saveFile = new SaveFile();

                     File.WriteAllText(Path(PROGRESS_KEY), JsonUtility.ToJson(_saveFile));
                 }
                 else
                 {
                     _saveFile = JsonUtility.FromJson<SaveFile>(File.ReadAllText(Path(PROGRESS_KEY)));
                 }

                 return _saveFile;
             }
         }
         
         private static ChapterNotesFile _chapterNotesFile;
         public static ChapterNotesFile ChapterNotesFile
         {
             get
             {
                 if (_chapterNotesFile != null)
                 {
                     return _chapterNotesFile;
                 }

                 if (!ExistFile(CHAPTER_NOTES_KEY))
                 {
                     _chapterNotesFile = new ChapterNotesFile();

                     File.WriteAllText(Path(CHAPTER_NOTES_KEY), JsonUtility.ToJson(_chapterNotesFile));
                 }
                 else
                 {
                     _chapterNotesFile = JsonUtility.FromJson<ChapterNotesFile>(File.ReadAllText(Path(CHAPTER_NOTES_KEY)));
                 }

                 return _chapterNotesFile;
             }
         }

         private static SettingFile _settingFile;
         private static SettingFile SettingFile
         {
             get
             {
                 if (_settingFile != null)
                 {
                     return _settingFile;
                 }

                 if (!ExistFile(SETTINGS_KEY))
                 {
                     _settingFile = new SettingFile();

                     File.WriteAllText(Path(SETTINGS_KEY), JsonUtility.ToJson(_settingFile));
                 }
                 else
                 {
                     _settingFile = JsonUtility.FromJson<SettingFile>(File.ReadAllText(Path(SETTINGS_KEY)));
                 }

                 return _settingFile;
             }
         }

         private static bool ExistFile(string key)
         {
             return File.Exists(Path(key));
         }

         public static string Path(string key)
         {
             return Application.persistentDataPath + $"/{key}_{Application.productName}.json";
         }
         
         private static void SaveJson(string key)
         {
             string jsonData = JsonUtility.ToJson(GetJson(key));
             File.WriteAllText(Path(key), jsonData);
#if STEAM_GAME
             SteamService.SaveFileToCloud(jsonData, key);
#endif
         }

         public static void SaveChapterNotesJson()
         {
             SaveJson(CHAPTER_NOTES_KEY);
         }

         private static object GetJson(string key)
         {
             object json = null;

             switch (key)
             {
                 case PROGRESS_KEY:
                     json = SaveFile;
                     break;

                 case SETTINGS_KEY:
                     json = SettingFile;
                     break;
                 
                 case CHAPTER_NOTES_KEY:
                     json = ChapterNotesFile;
                     break;
                 
                 case STATUSES_KEY:
                     json = StatusFlagFile;
                     break;
             }

             return json;
         }

         public static void SavePart(int current)
         {
             SaveFile.currentPart = current;
             SaveJson(PROGRESS_KEY);
         }

         public static void SaveScene(string sceneKey)
         {
             SaveFile.currentScene = sceneKey;
             SaveJson(PROGRESS_KEY);
         }
         
         public static string GetScene => SaveFile.currentScene;
         public static int GetPart => SaveFile.currentPart;

         public static event Action<int> CameraFilmChanged;

         public static int CameraFilmLeft
         {
             get => SaveFile.filmCount;
             set
             {
                 SaveFile.filmCount = value;
                 SaveJson(PROGRESS_KEY);
                 CameraFilmChanged?.Invoke(value);
             }
         }

         public static int HealthCount
         {
             get => SaveFile.healthCount;
             set
             {
                 SaveFile.healthCount = value;
                 SaveJson(PROGRESS_KEY);
             }
         }

         public static void SetChoose(string key, string choose)
         {
             Debug.Log("SHOW");
             ChoosesList choosesList = GetListFromJson(key);

             if (choosesList.chooseKeys == null) return;

             for (int i = 0; i < choosesList.chooseKeys.Length; i++)
             {
                 if (choosesList.chooseKeys[i] == choose)
                 {
                     choosesList.chooseStatus[i] = true;

                     SetChoosesList(key, choosesList);
                 }
             }
         }

         public static BgEnum GetCurrentBg()
         {
             return (BgEnum)SaveFile.currentBg;
         }

         public static void SetCurrentBg(BgEnum bgEnum)
         {
             int bg = (int)bgEnum;
             SaveFile.currentBg = bg;
             
             SaveJson(PROGRESS_KEY);
         }

         public static void SetChoosesList(string key, ChoosesList choosesList)
         {
             ChoosesList chooses = GetListFromJson(key);

             chooses.blockKey = choosesList.blockKey;
             chooses.chooseKeys = choosesList.chooseKeys;
             chooses.chooseStatus = choosesList.chooseStatus;

             SaveJson(PROGRESS_KEY);
         }


         public static ChoosesList GetListFromJson(string key, out bool isFirstInit)
         {
             ChoosesList choosesList = new ChoosesList();
             isFirstInit = false;

             foreach (var choose in SaveFile.choosesLists)
             {
                 if (choose.blockKey == key)
                 {
                     return choose;
                 }
             }

             isFirstInit = true;
             SaveFile.choosesLists.Add(choosesList);
             SaveJson(PROGRESS_KEY);

             return choosesList;
         }

         private static ChoosesList GetListFromJson(string key)
         {
             ChoosesList choosesList = new ChoosesList();

             foreach (var choose in SaveFile.choosesLists)
             {
                 if (choose.blockKey == key)
                 {
                     choosesList = choose;
                 }
             }

             return choosesList;
         }

         public static bool GetStatusValue(StatusEnum statusEnum)
         {
             int flag = StatusFlagFile.statuses[(int)statusEnum];
             return flag == 1;
         }

         public static void SetStatusValue(StatusEnum statusEnum, bool status)
         {
             bool changed = GetStatusValue(statusEnum) != status;
             StatusFlagFile.statuses[(int)statusEnum] = status ? 1 : 0;
             SaveJson(STATUSES_KEY);
             if (changed)
                 DemoAnalytics.Track("StoryStatusChanged", $"StoryStatusChanged:{statusEnum}:{status}", data:
                     new Dictionary<string, object> { { "StatusID", statusEnum.ToString() }, { "StatusValue", status }, { "SceneID", GetScene } });
         }

         public static int GetIntValue(CountType countType)
         {
             return StatusFlagFile.countValue[(int)countType];
         }
         
         public static void SetIntValue(CountType countType, int value)
         {
             StatusFlagFile.countValue[(int)countType] = value;
             SaveJson(STATUSES_KEY);
         }

         public static int GetIntValue(KillerName countType)
         {
             return StatusFlagFile.killersValue[(int)countType];
         }

         public static void SetIntValue(KillerName countType, int value)
         {
             StatusFlagFile.killersValue[(int)countType] = value;
             SaveJson(STATUSES_KEY);
         }

         public static void ResetAllSaves()
         {
             PlayerPrefs.DeleteAll();

             _saveFile = new SaveFile();
             _chapterNotesFile = new ChapterNotesFile();
             _statusFlagFile = new StatusFlagFile();

             SaveJson(CHAPTER_NOTES_KEY);
             SaveJson(PROGRESS_KEY);
             SaveJson(STATUSES_KEY);
         }
         
         public static float MusicVolume
         {
             get => SettingFile.musicVolume;
             set
             {
                 bool changed = SettingFile.musicVolume != value;
                 SettingFile.musicVolume = value;
                 SaveJson(SETTINGS_KEY);
                 if (changed)
                     DemoAnalytics.SettingChanged("music_volume", value);
             }
         }
         
         public static float AudioVolume
         {
             get => SettingFile.soundVolume;
             set
             {
                 bool changed = SettingFile.soundVolume != value;
                 SettingFile.soundVolume = value;
                 SaveJson(SETTINGS_KEY);
                 if (changed)
                     DemoAnalytics.SettingChanged("sound_volume", value);
             }
         }
         
         public static bool DialogKeyboardMouseEnabled
         {
             get => SettingFile.dialogKeyboardMouseEnabled;
             set
             {
                 bool changed = SettingFile.dialogKeyboardMouseEnabled != value;
                 SettingFile.dialogKeyboardMouseEnabled = value;
                 SaveJson(SETTINGS_KEY);
                 if (changed)
                     DemoAnalytics.SettingChanged("dialog_keyboard_mouse", value ? "on" : "off");
             }
         }

         public static float TypingSpeed
         {
             get => SettingFile.typingSpeed;
             set
             {
                 bool changed = SettingFile.typingSpeed != value;
                 SettingFile.typingSpeed = value;
                 SaveJson(SETTINGS_KEY);
                 if (changed)
                     DemoAnalytics.SettingChanged("text_speed", value);
             }
         }
         
         public static float BrightnessValue
         {
             get => SettingFile.brightnessValue;
             set
             {
                 bool changed = SettingFile.brightnessValue != value;
                 SettingFile.brightnessValue = value;
                 SaveJson(SETTINGS_KEY);
                 if (changed)
                     DemoAnalytics.SettingChanged("brightness", value);
             }
         }
         
         public static bool BrightnessStatus
         {
             get => SettingFile.isBrightnessWasChange;
             set
             {
                 SettingFile.isBrightnessWasChange = value;
                 SaveJson(SETTINGS_KEY);
             }
         }

         public static TranslatorLanguages LanguageStatus
         {
             get => SettingFile.currentLang;

             set
             {
                 bool changed = SettingFile.currentLang != value;
                 SettingFile.currentLang = value;
                 SaveJson(SETTINGS_KEY);
                 if (changed)
                     DemoAnalytics.SettingChanged("language", value.ToString());
             }
         }

         public static void SaveGame(int index)
         {
             string pathProgress = Path($"{PROGRESS_KEY}_{index}_save");
             string pathStatuses = Path($"{STATUSES_KEY}_{index}_save");
             string pathChapter = Path($"{CHAPTER_NOTES_KEY}_{index}_save");
             
             string saveFileJson = JsonUtility.ToJson(SaveFile);
             string statusFlagFileJson = JsonUtility.ToJson(StatusFlagFile);
             string chapterNotesFileJson = JsonUtility.ToJson(ChapterNotesFile);
             
             File.WriteAllText(pathProgress, saveFileJson);
             File.WriteAllText(pathStatuses, statusFlagFileJson);
             File.WriteAllText(pathChapter, chapterNotesFileJson);
             
#if STEAM_GAME
             SteamService.SaveFileToCloud(saveFileJson, pathProgress);
             SteamService.SaveFileToCloud(statusFlagFileJson, pathStatuses);
             SteamService.SaveFileToCloud(chapterNotesFileJson, pathChapter);
#endif
         }

         public static bool TryGetSaveGame(int index, out SaveFile saveFile)
         {
             saveFile = null;
             
             string pathProgress = Path($"{PROGRESS_KEY}_{index}_save");
             string pathStatuses = Path($"{STATUSES_KEY}_{index}_save");
             string pathChapter = Path($"{CHAPTER_NOTES_KEY}_{index}_save");

             if (!File.Exists(pathProgress) || 
                 !File.Exists(pathStatuses) || 
                 !File.Exists(pathChapter))
                 return false;
             
             saveFile = JsonUtility.FromJson<SaveFile>(File.ReadAllText(pathProgress));

             return true;
         }

         public static void SetLoadGame(int index)
         {
             string pathProgress = Path($"{PROGRESS_KEY}_{index}_save");
             string pathStatuses = Path($"{STATUSES_KEY}_{index}_save");
             string pathChapter = Path($"{CHAPTER_NOTES_KEY}_{index}_save");

             if (!File.Exists(pathProgress) || 
                 !File.Exists(pathStatuses) || 
                 !File.Exists(pathChapter))
                 return;
             
             _saveFile = JsonUtility.FromJson<SaveFile>(File.ReadAllText(pathProgress));
             _statusFlagFile = JsonUtility.FromJson<StatusFlagFile>(File.ReadAllText(pathStatuses));
             _chapterNotesFile = JsonUtility.FromJson<ChapterNotesFile>(File.ReadAllText(pathChapter));
             
             SaveJson(PROGRESS_KEY);
             SaveJson(STATUSES_KEY);
             SaveJson(CHAPTER_NOTES_KEY);
         }
     }

     [Serializable]
     public class SaveFile
     {
         public int filmCount = 10;
         public int healthCount = GlobalConstant.MAX_HEALTH;
         public int currentBg = -1;
         public int currentPart = 0;
         public string currentScene = "scene_0_0";

         public List<ChoosesList> choosesLists = new();
     }

     [Serializable]
     public class SettingFile
     {
         public bool dialogKeyboardMouseEnabled = false;
         public float musicVolume = 1.0f;
         public float soundVolume = 1.0f;
         public float typingSpeed = 0.5f;
         public float brightnessValue = 0.5f;
         public bool isBrightnessWasChange = false;
         public TranslatorLanguages currentLang = TranslatorLanguages.UKR;
     }

     [Serializable]
     public class ChoosesList
     {
         public string blockKey;
         public string[] chooseKeys;
         public bool[] chooseStatus;
         public bool isUseCamera;
     }
     
     [Serializable]
     public class ChapterNotesFile
     {
         public List<NoteChapterPart> chapters = new();
     }

     [Serializable]
     public class NoteChapterPart
     {
         public string name;
         public string text;
     }

     [Serializable]
     public class StatusFlagFile
     {
         public int[] statuses = new int[Enum.GetNames(typeof(StatusEnum)).Length];
         public int[] killersValue = new int[Enum.GetNames(typeof(KillerName)).Length];
         public int[] countValue = new int[Enum.GetNames(typeof(CountType)).Length];
     }
 }
