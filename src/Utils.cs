using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cerveza_Cristal
{
    public enum LevelTypes
    {
        ARCTIC = 0,
        MANOR = 1,
        MUSEUM = 2,
        WIZARD = 3,
        NONE = 4
    }

    public static class Utils
    {

        public static readonly int VALUABLE_LAYER_MASK = LayerMask.NameToLayer("PhysGrabObject");

        public const string UNIQUE_ORG_STRING = "com.nooterdooter.cerveza_cristal";

        private static ManualLogSource _logger { get; set; } = null;


        public static string LevelTypeString(LevelTypes levelType)
        {
            string result = "Level - ";

            switch (levelType)
            {
                case LevelTypes.ARCTIC:
                    result += "Arctic";
                    break;
                case LevelTypes.MANOR:
                    result += "Manor";
                    break;
                case LevelTypes.WIZARD:
                    result += "Wizard";
                    break;
                case LevelTypes.MUSEUM:
                    result += "Museum";
                    break;
                default:
                    result += "NON-EXTRACTION LEVEL";
                    break;
            }

            return result;
        }

        public static void SetLogger(ManualLogSource logger)
        {
            _logger = logger;
        }

        public static RunManager GetRunManager()
        {
            RunManager result = RunManager.instance;

            if (result == null)
            {
                throw new RepoSingletonNullException(typeof(RunManager));
            }

            return result;
        }

        public static ValuableDirector GetValuableDirector()
        {
            ValuableDirector result = ValuableDirector.instance;

            if (result == null)
            {
                throw new RepoSingletonNullException(typeof(ValuableDirector));
            }

            return result;
        }

        public static GameDirector GetGameDirector()
        {
            GameDirector result = GameDirector.instance;

            if (result == null)
            {
                throw new RepoSingletonNullException(typeof(GameDirector));
            }

            return result;
        }

        public static bool IsExtractionLevelRunning()
        {
            try
            {
                RunManager runManager = GetRunManager();

                Level level = runManager.levelCurrent;

                List<Level> nonExtractionLevels = [runManager.levelLobby, runManager.levelLobbyMenu,
             runManager.levelMainMenu, runManager.levelRecording, runManager.levelSplashScreen, runManager.levelTutorial,
                    .. runManager.levelArena,
                    .. runManager.levelShop,];

                return level != null && !nonExtractionLevels.Contains(level);
            }
            catch (RepoSingletonNullException e)
            {
                _logger.LogWarning(string.Format("Could not determine if an extraction level is running due to the following exception: {0}", e.Message));
                return false;
            }
        }

        public static bool IsMultiplayer()
        {
            return SemiFunc.IsMultiplayer();
        }

        public static List<GameObject> GetLevelModValuableInstances(ValuableAddition addition)
        {
            return GetLevelGameObjectsByName(addition.Name);
        }

        public static List<GameObject> GetLevelGameObjectsByName(Regex regex)
        {
            List<GameObject> result = new List<GameObject>();

            if (!IsExtractionLevelRunning())
            {
                _logger.LogWarning("Could not get the GameObjects for the level because no extraction level is running!");
                return result;
            }


            foreach (GameObject m in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (regex.IsMatch(m.name))
                {
                    result.Add(m);
                }
            }

            return result;
        }

        public static List<GameObject> GetLevelGameObjectsByName(List<string> modulesNames)
        {
            List<GameObject> result = [];

            foreach (string name in modulesNames)
            {
                result.AddRange(GetLevelGameObjectsByName(name));
            }

            return result;
        }

        public static List<GameObject> GetLevelGameObjectsByName(string moduleName)
        {
            return GetLevelGameObjectsByName(new Regex($"({moduleName})"));
        }

        public static List<GameObject> GetChildObjectsByName(GameObject parent, string nameContains)
        {
            return GetChildObjectsByName(parent: parent, regex: new Regex($"({nameContains})"));
        }

        public static List<GameObject> GetChildObjectsByName(GameObject parent, Regex regex)
        {
            List<GameObject> result = [];

            foreach (Transform childT in parent.GetComponentsInChildren<Transform>())
            {
                GameObject child = childT.gameObject;
                if (regex.IsMatch(child.name))
                {
                    result.Add(child);
                }
            }

            return result;
        }

        public static List<ValuableObject> ContainedValuables(GameObject volume)
        {
            // Temporary HashSet to make sure we don't count valuables twice.
            HashSet<ValuableObject> valuableHs = [.. volume.gameObject.GetComponentsInChildren<ValuableObject>()];

            return [.. valuableHs.ToList()];
        }

        public static void SpawnModValuable(ModValuableRegistry registry, ValuableAddition valuable)
        {
            // Check to make sure that an extraction level has been started.
            if (!IsExtractionLevelRunning())
            {
                throw new RepoInvalidActionException(action: string.Format("spawn the following custom valuable: {0}", registry.GetRegistryName(valuable)), reason: "an extraction level is not running");
            }

            GameDirector director;
            try
            {

                director = GetGameDirector();
                if (!IsMultiplayer())
                {
                    Transform playerTransform = director.PlayerList[0].gameObject.transform;
                    UnityEngine.Object.Instantiate(registry.GetRegistryEntry(valuable).Item1, playerTransform.position, playerTransform.rotation);
                }
                else if (SemiFunc.IsMasterClient())
                {
                    // Find the PlayerAvatar associated with the MasterClient
                    PlayerAvatar masterPlayer = null;
                    foreach (PlayerAvatar player in director.PlayerList)
                    {
                        if (player.photonView.Owner == PhotonNetwork.MasterClient)
                        {
                            masterPlayer = player;
                            break;
                        }
                    }

                    Transform playerTransform = masterPlayer.gameObject.transform;
                    PhotonNetwork.InstantiateRoomObject(registry.GetRegistryName(valuable), playerTransform.position, playerTransform.rotation);
                }

            }
            catch (RepoSingletonNullException e)
            {
                _logger.LogWarning(string.Format("Could not spawn {0} due to the following exception: {1}", valuable.AssetName, e.Message));
            }

        }

        public static List<PlayerAvatar> GetActivePlayers()
        {
            List<PlayerAvatar> result = [];

            PlayerAvatar[] playerAvatars = Object.FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None);

            foreach (PlayerAvatar p in playerAvatars)
            {
                FieldInfo isDisabledField = p.GetType().GetField("isDisabled", BindingFlags.Instance | BindingFlags.NonPublic);
                bool isDisabled = (bool)isDisabledField.GetValue(p);
                FieldInfo playerNameField = p.GetType().GetField("playerName", BindingFlags.Instance | BindingFlags.NonPublic);
                string playerName = playerNameField.GetValue(p) as string;
                // Valid PlayerController checks
                if (!isDisabled && playerName != null && !string.IsNullOrEmpty(playerName))
                {
                    result.Add(p);
                }
            }

            return result;
        }
    }

}
