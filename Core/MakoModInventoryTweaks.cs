using BepInEx;
using BepInEx.Logging;
using CPCS.Linq.System;
using HarmonyLib;
using HarmonyLib.Tools;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using MakoModInventoryTweaks.Patch.Valheim;
using MakoModInventoryTweaks.Patch.OctoPack;
using MakoModInventoryTweaks.Patch.StorageMaster;

namespace MakoModInventoryTweaks
{
    [BepInPlugin("Makotache.MakoModInventoryTweaks", "MakoMod - InventoryTweaks", BuildInfo.Version)]
    [BepInProcess("valheim.exe")]
    public class MakoModInventoryTweaks : BaseUnityPlugin
    {
        public static MakoModInventoryTweaks instance;
        public static ManualLogSource log;
        private static Assembly currentAssembly;
        private readonly Harmony harmony = new Harmony("Makotache.MakoModInventoryTweaks");

        private void Awake()
        {
            instance = this;
            log = Logger;

            LoadAssemblies();
            Makonfigs.InitConfig();

            if (Makonfigs.modIsEnabled)
            {
                harmony.PatchAll();
                harmony.PatchAll(typeof(Game_Patch));
                harmony.PatchAll(typeof(Inventory_Patch));
                harmony.PatchAll(typeof(InventoryGrid_Patch));
                harmony.PatchAll(typeof(InventoryGui_Patch));
                //harmony.PatchAll(typeof(Player_Patch));
                //Inventory_Patch.Load(harmony);
            }
        }

        private void Start()
        {
            Makonfigs.augaModIsPresent = CPCS_MakoModIT.PluginExist("randyknapp.mods.auga");
            Makonfigs.augaLiteModIsPresent = CPCS_MakoModIT.PluginExist("ZenDragon.AugaLite");
            Makonfigs.equipmentAndQuickSlotsIsPresent = CPCS_MakoModIT.PluginExist("randyknapp.mods.equipmentandquickslots");
            Makonfigs.storageMasterIsPresent = CPCS_MakoModIT.PluginExist("charmingbeaver.valheim.storagemaster");
            Makonfigs.octoPackIsPresent = CPCS_MakoModIT.PluginExist("OctoPack");


            /*if (StaticMembers.equipmentAndQuickSlotsIsPresent && false)//flag eaqs
            {
                Type invExtEAQSType = AccessTools.TypeByName("InventoryExtensions");
                WrapperCompatibility.method_EAQS_Extended = AccessTools.Method(invExtEAQSType, "Extended", new Type[] { typeof(Inventory) });
            }*/

            if (Makonfigs.storageMasterIsPresent)
            {
                Initialize();
            }

            if (Makonfigs.octoPackIsPresent)
            { OctoPack_Patch.Load(harmony); }
        }

        private void Update()
        {
            if (!Makonfigs.modIsEnabled || !Makonfigs.playerHasArrived)
            {
                Weight.Disable();
                return;
            }

            Weight.Update();
            InventoryFeatures.Update();
        }

        //charge les librairies CPCS et CPCS_UnityEngine
        private static void LoadAssemblies()
        {
            currentAssembly = Assembly.GetExecutingAssembly();
            
            LoadAssembly("CPCS.dll");
            LoadAssembly("CPCS_UnityEngine.dll");
        }

        private void Initialize()
        {
            Assembly assembly = LoadAssembly("MakoMod_InventoryTweaks_StorageMaster_Compat.dll");            
            Type type = assembly.GetType("MakoMod_InventoryTweaks_StorageMaster_Compat.MakoMod_InventoryTweaks_StorageMaster_Compat"); 

            MethodInfo initialize = AccessTools.Method(type, "Initialize", new Type[] { typeof(Harmony), typeof(ManualLogSource) });
            string version = (string)initialize.Invoke(null, new object[] { harmony, log });
            StorageWindow_Patch.Load(harmony, assembly);

            log.LogInfo("Compatibility for 'InventoryTweaks & StorageMaster' Loaded - v" + version);
        }

        private static Assembly LoadAssembly(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream(currentAssembly.GetName().Name + ".Res." + name))
            {
                byte[] array = new byte[stream.Length];
                stream.Read(array, 0, array.Length);

                return Assembly.Load(array);
            }
        }
    }
}