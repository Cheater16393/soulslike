using System;
using System.Collections.Generic;
using UnityEngine;

namespace Souls.Progression
{
    [Serializable]
    public sealed class SaveGame
    {
        public Vector3 playerPosition;
        public string checkpointId = string.Empty;
        public int essence;
        public List<string> permanentlyDead = new List<string>();
        public int slotVersion = 1;
    }

    public static class SaveSystem
    {
        const string FilePrefix = "souls_save_slot";

        public static string PathFor(int slot = 0) =>
            System.IO.Path.Combine(Application.persistentDataPath, FilePrefix + slot + ".json");

        public static void Save(SaveGame data, int slot = 0)
        {
            if (data == null) return;
            try
            {
                string json = JsonUtility.ToJson(data, true);
                System.IO.File.WriteAllText(PathFor(slot), json);
            }
            catch (Exception e)
            {
                Debug.LogError("Save failed: " + e.Message);
            }
        }

        public static SaveGame Load(int slot = 0)
        {
            string path = PathFor(slot);
            if (!System.IO.File.Exists(path)) return null;
            try
            {
                return JsonUtility.FromJson<SaveGame>(System.IO.File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogError("Load failed: " + e.Message);
                return null;
            }
        }
    }
}
