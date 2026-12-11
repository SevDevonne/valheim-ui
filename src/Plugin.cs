using BepInEx;
using HarmonyLib;

namespace ValeriusUI
{
    [BepInDependency(Jotunn.Main.ModGuid)]
    [BepInPlugin(UIComponentsPlugin.Guid, "Valerius UI Components", ModIdentity.Version)]
    public sealed class UIComponentsPlugin : BaseUnityPlugin
    {
        public const string Guid = "valerius.uicomponents";

        private void Awake()
        {
            if (Jotunn.Managers.GUIManager.IsHeadless())
                return;
            new Harmony(Guid).PatchAll();
            ComponentGallery.RegisterCommands(gameObject, message => Logger.LogInfo(message));
        }

        private void OnDestroy() => new Harmony(Guid).UnpatchSelf();
    }
}
