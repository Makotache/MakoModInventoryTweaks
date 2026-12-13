using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MakoModInventoryTweaks.Patch.OctoPack
{
    public static class OctoPack_Patch
    {
        public static void Load(Harmony harmony)
        {
            BackpackInventory_Patch.Load(harmony);
            CraftingSearchView_Patch.Load(harmony);
        }
    }
}
