using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static ItemDrop;

namespace MakoModInventoryTweaks.Patch.Valheim
{
    public static class Player_Patch
    {
        public static MethodInfo method_Player_UseItem { get; set; } = AccessTools.Method(typeof(Player), nameof(Player.UseItem), new Type[] { typeof(Inventory), typeof(ItemData), typeof(bool) });


        
    }
}
