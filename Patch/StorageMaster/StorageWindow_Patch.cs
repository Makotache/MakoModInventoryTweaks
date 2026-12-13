using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MakoModInventoryTweaks.Patch.StorageMaster
{
    public static class StorageWindow_Patch
    {
        private static PropertyInfo property_StorageWindow_IsOpen;

        public static void Load(Harmony harmony)
        {
            Type type_StorageWindow = AccessTools.TypeByName("StorageMaster.UI.StorageWindow");

            property_StorageWindow_IsOpen = AccessTools.Property(type_StorageWindow, "IsOpen");
        }

        public static bool IsOpen => (bool)property_StorageWindow_IsOpen.GetValue(null);
    }
}
