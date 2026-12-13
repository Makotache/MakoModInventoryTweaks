using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MakoModInventoryTweaks.Patch.Valheim
{
    public static class Game_Patch
    {
        [HarmonyPatch(typeof(Game), "Start")]
        [HarmonyPostfix]
        private static void Start()
        {
            SortButtonInventoryRoot.AddSortButtons(InventoryGui.instance.m_playerGrid);
            InventoryGrid_Patch.Load();
        }


        [HarmonyPatch(typeof(Game), "UpdateRespawn", new Type[] { typeof(float) })]
        [HarmonyPostfix]
        private static void UpdateRespawn(float dt, bool ___m_firstSpawn)
        {
            Makonfigs.playerHasArrived = !___m_firstSpawn;
        }


        [HarmonyPatch(typeof(Game), "Shutdown")]
        [HarmonyPostfix]
        private static void Shutdown()
        {
            Weight.Reset();
            Makonfigs.Reset();
            InventoryFeatures.Reset();
            SortButtonInventoryRoot.Reset();
        }
    }
}
