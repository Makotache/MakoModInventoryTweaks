using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;

namespace MakoModInventoryTweaks.Patch.OctoPack
{
    public static class CraftingSearchView_Patch
    {
        #region fix searchbar
        private static FieldInfo field_CraftingSearchView_input;
        private static TMP_InputField searchField => (TMP_InputField)field_CraftingSearchView_input.GetValue(instance);
        private static object instance;

        public static void Load(Harmony harmony)
        {
            Type type_CraftingSearchView = AccessTools.TypeByName("OctoPack.CraftingSearchView");
            
            harmony.Patch(
                AccessTools.Method(type_CraftingSearchView, "Ensure", new[] { typeof(InventoryGui) }),
                postfix: new HarmonyMethod(AccessTools.Method(
                    typeof(CraftingSearchView_Patch),
                    nameof(Ensure))
                )
            );



            harmony.Patch(
               AccessTools.Method(typeof(Chat), nameof(Chat.HasFocus)),
               postfix: new HarmonyMethod(AccessTools.Method(
                   typeof(CraftingSearchView_Patch),
                   nameof(HasFocus))
               )
           );

            field_CraftingSearchView_input = AccessTools.Field(type_CraftingSearchView, "Input");
        }

        private static void HasFocus(ref bool __result)
        {
            __result |= IsSearchFieldFocused();
        }

        private static bool IsSearchFieldFocused()
        {
            return searchField != null
                && searchField.isActiveAndEnabled
                && searchField.isFocused;
        }

        private static void Ensure(object __instance) => instance = __instance;
        #endregion
    }
}
