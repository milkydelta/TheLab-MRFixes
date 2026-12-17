using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System.Reflection;
using Valve.VR;
using UnityEngine;

namespace milkydelta.MRfixes;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    internal Harmony harmony;

    static string[] removeComponents = {"SteamVR_Behaviour_Pose"};

    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;

        harmony =  new Harmony(MyPluginInfo.PLUGIN_GUID);

        Logger.LogInfo("Patching...");
        harmony.PatchAll(Assembly.GetExecutingAssembly());
        Logger.LogInfo("Patched!");

        Logger.LogInfo("Loading Prefab");
        GameObject go = Resources.Load<GameObject>("SteamVR_ExternalCamera");

        if (go != null) {
            Logger.LogInfo($"Prefab Instance ID: {go.GetInstanceID()}");

            //For every first-level child (there should only be one)
            for (int i = 0; i < go.transform.childCount; i++) {
                var childObject = go.transform.GetChild(i).gameObject;

                //Try to find the unwanted components
                foreach (var componentName in removeComponents) {
                    var bad = childObject.GetComponent(componentName);

                    if (bad != null) {
                        //If we *do* find one, eliminate it.
                        Logger.LogInfo($"Found '{componentName}' on '{childObject.name}', destroying.");
                        UnityEngine.Object.Destroy(bad);
                    }
                }
            }
        }

        if (SteamVR_Settings.instance.legacyMixedRealityCamera){
            Logger.LogInfo("Game is using legacy mixed reality tracking. That means the third controller/tracker.");
        } else {
            Logger.LogInfo("Game is using action/pose-based mixed reality tracking.");
        }


        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
    }

    private void OnDestroy()
    {
        harmony.UnpatchSelf();
        Logger.LogInfo("Removed Patches");
    }
}

[HarmonyPatch(typeof(SteamVR_Behaviour_Pose), "OnEnable")]
class PatchBP {
    static void Prefix(SteamVR_Behaviour_Pose __instance)
    {
        // This shouldn't really matter. Prefabs don't experience OnEnable(),
        // and I remove the BehaviourPose right after Loading it. However, if
        // something does slip through, the camera action will always draw
        // from tracker role camera.

        // Honestly, this is just left over from experimentation.
        // I tried patching BehaviourPose before I found ActionPose's
        // deserialisation stuff, and it isn't breaking anything (i hope)

        Plugin.Logger.LogInfo("BehaviourPose OnEnable:"+__instance.name);
        if (__instance.poseAction.GetPath().ToLower().Contains("externalcamera"))
        {
            __instance.inputSource = SteamVR_Input_Sources.Camera;
        }
    }

}

[HarmonyPatch(typeof(SteamVR_Action_Pose), "UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize")]
class PatchAP {
    static bool Prefix(SteamVR_Action_Pose __instance)
    {
        // This fires when an Action_Pose is deserialised from disk.
        // If an Action_Pose is created through code, this will not fire.

        // The method I'm patching calls some initialisation logic.
        // Following that code is a mess of inheritance, but the thing
        // to know is that disabling it fixes things.


        Plugin.Logger.LogInfo("Deserialised ActionPath: "+__instance.GetPath());

        if (__instance.GetPath().ToLower().Contains("externalcamera"))
        {
            return false;
        }
        // I don't want to disable *all* serialised actions, only the camera one.
        return true;
    }
}


