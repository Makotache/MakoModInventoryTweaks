using BepInEx;
using BepInEx.Bootstrap;
using CPCS.Linq.Collections;
using CPCS.Linq.System;
using CPCS_UnityEngine.Linq.WorldObject;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using static ItemDrop;
using static UnityEngine.RectTransform;

namespace MakoModInventoryTweaks
{
    public static class CPCS_MakoModIT
    {
        public static Vector2i NullVector2i { get; } = new Vector2i(-1, -1);

        public static Func<(Vector2i pos, int amount, ItemData item, Button button), bool> vector2iNullNoExist { get; } = vt => vt.pos != NullVector2i;
        public static Func<(Vector2i pos, int amount, ItemData item, Button button), bool> vector2iNullExist { get; } = vt => vt.pos == NullVector2i;


        //MakoMod
        public static void DebugLog(this Dictionary<InventoryGrid, List<ValueTuple<Vector2i, int, ItemData, Button>>> dictionary)
        {
            Debug.Log($"Taille Dictionaire => ({InventoryFeatures.CountStackItemInItemDropWhenLeftDrag()})");
            for (int i = 0; i < dictionary.Count; i++)
            {
                InventoryGrid inventoryGrid = dictionary.ElementAt(i).Key;
                Debug.LogWarning($" - Dictionaire[{i}] => " + inventoryGrid);

                for (int u = 0; u < dictionary[inventoryGrid].Count; u++)
                {
                    ValueTuple<Vector2i, int, ItemData, Button> vt = dictionary[inventoryGrid][u];
                    if (vt.Item3 != null)
                    {
                        Debug.Log($"\t [{i}] => '{vt.Item1}', '{vt.Item2}', '{vt.Item3.m_stack}', '{vt.Item4.name}'");
                    }
                }
            }
        }


        public static void DebugLog(this Dictionary<Inventory, List<ItemData>> dictionary)
        {
            Debug.Log($"Taille Dictionaire => ({InventoryFeatures.CountStackItemInItemDropWhenLeftDrag()})");
            for (int i = 0; i < dictionary.Count; i++)
            {
                Inventory inventory = dictionary.ElementAt(i).Key;
                Debug.LogWarning($" - Dictionaire[{i}] => " + inventory);

                for (int u = 0; u < dictionary[inventory].Count; u++)
                {
                    ItemData item = dictionary[inventory][u];
                    Debug.Log("item.m_stack" + item.m_stack);
                }
            }
        }

        public static bool PluginExist(string guid)
        {
            foreach (KeyValuePair<string, PluginInfo> plugin in Chainloader.PluginInfos)
            {
                BepInPlugin metadata = plugin.Value.Metadata;
                if (metadata.GUID.Equals(guid))
                {
                    // found it
                    return true;
                }
            }
            return false;
        }

        public static void Log(this object obj)
        {
            if (Makonfigs.logging)
            { MakoModInventoryTweaks.log.LogInfo(obj); }
        }

        public static void LogWarn(this object obj)
        {
            if (Makonfigs.logging)
            { MakoModInventoryTweaks.log.LogWarning(obj); }
        }


        public static bool CompareInfoByString(this MethodBase methodA, MethodBase methodB, bool ignoreCase = false)
        {
            bool result_name = methodA.Name.Contains(methodB.Name, ignoreCase);

            if (!result_name)
            { result_name = methodB.Name.Contains(methodA.Name, ignoreCase); }


            bool result_declaringType = methodA.DeclaringType == methodB.DeclaringType;
            return result_name && result_declaringType;
        }


        //CPCS_String
        public static bool IsInFirstPositionComparedTo(this string str, string otherStr, string originalOrder, bool ignoreCase)
        {
            string shortStr = str.Length > otherStr.Length ? otherStr : str;

            for (int name_index = 0; name_index < shortStr.Length; name_index++)
            {
                if (str[name_index] != otherStr[name_index])
                { return originalOrder.IndexOf(str[name_index], ignoreCase) < originalOrder.IndexOf(otherStr[name_index], ignoreCase); }
            }

            return shortStr == str;
        }
    }
}

public static class CPCS_TestUnity
{
    public static GameObjectHierarchy GetAllHierarchy(this GameObject obj)
    {
        return obj.transform.GetAllHierarchy();
    }

    public static GameObjectHierarchy GetAllHierarchy(this Component obj)
    {
        return GameObjectHierarchy.CreateAllHierarchy(obj.gameObject);
    }


    public static GameObject Parent(this GameObject obj)
    {
        return obj.transform.Parent();
    }

    public static GameObject Parent(this Component obj)
    {
        if (obj.transform.parent != null)
        {
            return obj.transform.parent.gameObject;
        }
        return null;
    }


    public static GameObject[] GetDirectChilds(this GameObject obj)
    {
        return obj.transform.GetDirectChilds();
    }
    public static GameObject[] GetDirectChilds(this Component obj)
    {
        List<GameObject> result = new List<GameObject>();
        for (int i = 0; i < obj.transform.childCount; i++)
        {
            Transform child = obj.transform.GetChild(i);
            if (child.parent != obj.transform)
            {
                break;
            }
            result.Add(child.gameObject);
        }
        return result.ToArray();
    }



    public static bool IsUpper(this char c)
    {
        return c == c.ToString().ToUpper()[0];
    }

    public static bool IsLower(this char c)
    {
        return c == c.ToString().ToLower()[0];
    }

    //CPCS_String
    public static string CreateCustomSpace(int countCustomSpace, string customSpace)
    {
        string result = "";
        for (int i = 0; i < countCustomSpace; i++)
        {
            result += customSpace;
        }

        return result;
    }
}

public class GameObjectHierarchy
{
    [Flags]
    public enum GenerateDirection
    {
        Childs = 1,
        Parents = 2,
        Both = 3,
        Default = 4,
    }

    public GameObject instance { get; private set; }
    public string name => instance.name;
    public GameObjectHierarchy parent { get; private set; }
    public GameObjectHierarchy[] childs { get; private set; }
    public GenerateDirection defaultDirection { get; private set; }

    private GameObjectHierarchy(GameObject obj, GameObjectHierarchy parent, GenerateDirection generateDirection = GenerateDirection.Both)
    {
        if (generateDirection == GenerateDirection.Default)
        {
            generateDirection = GenerateDirection.Both;
        }

        defaultDirection = generateDirection;

        instance = obj;
        this.parent = parent;

        List<GameObjectHierarchy> childrens = new List<GameObjectHierarchy>();
        if (defaultDirection.ContainsInt16(GenerateDirection.Childs))
        {
            instance.GetDirectChilds().ForEach(c => childrens.Add(new GameObjectHierarchy(c, this, defaultDirection)));
        }
        childs = childrens.ToArray();
    }

    private GameObjectHierarchy(GameObject obj, GenerateDirection generateDirection = GenerateDirection.Both) :
        this(obj, CreateParent(obj, generateDirection), generateDirection)
    { }

    public int CountParent()
    {
        return instance.GetParentsName().Length;
    }

    public GameObjectHierarchy GetTopMostParent()
    {
        GameObjectHierarchy result = null;
        GameObjectHierarchy tmpParent = parent;
        while (tmpParent != null)
        {
            result = tmpParent;
            tmpParent = tmpParent.parent;
        }

        return result;
    }

    /// <summary>
    /// ne fais que les enfants
    /// </summary>
    /// <returns></returns>
    public string ToString(GenerateDirection generateDirection = GenerateDirection.Default,
        bool generateChildsOfParents = true, string specifyCurrentInstanceKeyWord = " - (this)", int tabSize = 5)
    {
        if (generateDirection == GenerateDirection.Default)
        {
            generateDirection = defaultDirection;
        }

        Debug.Log("generateDirection => " + generateDirection);

        switch (generateDirection)
        {
            case GenerateDirection.Childs:
                return DeepChildsToString(this, this, specifyCurrentInstanceKeyWord, tabSize);

            case GenerateDirection.Parents:
                return ParentsToString(this, generateChildsOfParents, specifyCurrentInstanceKeyWord, tabSize);

            default:
                GameObjectHierarchy topMostParent = GetTopMostParent();
                return DeepChildsToString(this, topMostParent ?? this, specifyCurrentInstanceKeyWord, tabSize);
        }
    }

    private static string ParentsToString(GameObjectHierarchy originalInstance, bool generateChildsOfParents, string specifyCurrentInstanceKeyWord, int tabSize)
    {
        GameObjectHierarchy parent = originalInstance.parent;
        string result = "";

        if (generateChildsOfParents)
        {
            while (parent != null)
            {
                result = DirectChildsToString(originalInstance, parent, specifyCurrentInstanceKeyWord, tabSize) + result;
            }
        }
        else
        {
            while (parent != null)
            {
                int index = parent.CountParent();
                string tabSpace = "\n  " + CPCS_TestUnity.CreateCustomSpace(index - 1, "|\t") + "|" + CPCS_TestUnity.CreateCustomSpace(tabSize, "-");

                result = "'" + parent.name + "'" + result;
                if (index > 0)
                {
                    result = tabSpace + result;
                }
            }

            result += "'" + originalInstance.name + "'" + specifyCurrentInstanceKeyWord;
        }

        return result;
    }
    private static string DirectChildsToString(GameObjectHierarchy originalInstance, GameObjectHierarchy hierarchy, string specifyCurrentInstanceKeyWord, int tabSize)
    {
        int index = hierarchy.CountParent();
        string tabSpace = "\n  " + CPCS_TestUnity.CreateCustomSpace(hierarchy.CountParent() - 1, "|\t") + "|" + CPCS_TestUnity.CreateCustomSpace(tabSize, "-");
        string result = "'" + hierarchy.name + "'";

        if (index > 0)
        {
            result = tabSpace + result;
        }

        tabSpace = "\n  " + CPCS_TestUnity.CreateCustomSpace(hierarchy.CountParent(), "|\t") + "|" + CPCS_TestUnity.CreateCustomSpace(tabSize, "-");

        for (int i = 0; i < hierarchy.childs.Length; i++)
        {
            GameObjectHierarchy child = hierarchy.childs[i];
            result += tabSpace + "'" + child.name + "'";
            if (child == originalInstance)
            {
                result += specifyCurrentInstanceKeyWord;
            }
        }

        return result;
    }

    private static string DeepChildsToString(GameObjectHierarchy originalInstance, GameObjectHierarchy hierarchy, string specifyCurrentInstanceKeyWord, int tabSize)
    {
        int index = hierarchy.CountParent();
        string tabSpace = "\n  " + CPCS_TestUnity.CreateCustomSpace(index - 1, "|\t") + "|" + CPCS_TestUnity.CreateCustomSpace(tabSize, "-");
        string result = "'" + hierarchy.name + "'";

        if (originalInstance.instance == hierarchy.instance)
        {
            result += specifyCurrentInstanceKeyWord;
        }

        if (index > 0)
        {
            result = tabSpace + result;
        }

        for (int i = 0; i < hierarchy.childs.Length; i++)
        {
            result += DeepChildsToString(originalInstance, hierarchy.childs[i], specifyCurrentInstanceKeyWord, tabSize);
        }

        return result;
    }

    public static GameObjectHierarchy CreateAllHierarchy(GameObject obj)
    {
        return new GameObjectHierarchy(obj);
    }

    public static GameObjectHierarchy CreateParentHierarchy(GameObject obj)
    {
        return new GameObjectHierarchy(obj, GenerateDirection.Parents);
    }

    public static GameObjectHierarchy CreateChildHierarchy(GameObject obj)
    {
        return new GameObjectHierarchy(obj, GenerateDirection.Childs);
    }

    private static GameObjectHierarchy CreateParent(GameObject child, GenerateDirection generateDirection)
    {
        GameObject parent = child.Parent();

        if (parent != null)
        {
            if (generateDirection.ContainsInt16(GenerateDirection.Parents))
            {
                return new GameObjectHierarchy(child.Parent(), generateDirection);
            }
            else
            {
                return new GameObjectHierarchy(child.Parent(), null, generateDirection);
            }
        }

        return null;
    }
}