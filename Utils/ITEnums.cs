using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MakoModInventoryTweaks
{
    public enum AmountTextOneItemLeft
    {
        Default,
        JustOne,
        None
    }

    public enum Click
    {
        Right,
        Left,
        None
    }

    public enum ButtonType
    {
        Order,
        Filling,
        FillingMode,
        AscendingDescending
    }

    public enum PickupIntoHotbar
    {
        EquipmentOnly,
        None,
        AllItems,
    }

    public enum PriorityTarget
    {
        [Description("SameType")]
        SameType = 0x_100,
        [Description("SameType > Targeted")]
        SameType_Targeted = 0x_120,
        [Description("SameType > Targeted > Random")]
        SameType_Targeted_Random = 0x_125,
        [Description("SameType > Random")]
        SameType_Random = 0x_105,

        [Description("Targeted")]
        Targeted = 0x_200,
        [Description("Targeted > SameType")]
        Targeted_SameType = 0x_210,
        [Description("Targeted > SameType > Random")]
        Targeted_SameType_Random = 0x_215,
        [Description("Targeted > Random")]
        Targeted_Random = 0x_205
    }
}
