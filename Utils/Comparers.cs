using MakoModInventoryTweaks.Patch;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ItemDrop;

namespace MakoModInventoryTweaks
{
    public class ComparatorSortInventory : IComparer<KeyValuePair<string, List<ItemData>>>
    {
        private readonly int _mode;
        //Type de trie
        //  -(0) alphabétique
        //  -(1) nombre d'item
        //  -(2) nombre de stack
        //  -(3) le poids
        public ComparatorSortInventory(int mode)
        {
            _mode = mode;
        }

        public int Compare(KeyValuePair<string, List<ItemData>> xKvp, KeyValuePair<string, List<ItemData>> yKvp)
        {
            string xName = xKvp.Value[0].GetLocalizedName();
            string yName = yKvp.Value[0].GetLocalizedName();

            List<ItemData> xItems = xKvp.Value;
            List<ItemData> yItems = yKvp.Value;

            int result = 0;

            switch (_mode)
            {
                // nombre d'item
                case 1:
                    int xCountItem = xItems.Sum(item => item.m_stack);
                    int yCountItem = yItems.Sum(item => item.m_stack);
                    result = xCountItem.CompareTo(yCountItem);
                    break;

                //nombre de stack
                case 2:
                    int xCountStack = xItems.Count;
                    int yCountStack = yItems.Count;
                    result = xCountStack.CompareTo(yCountStack);
                    break;

                //poids
                case 3:
                    float xCountWeight = xItems.Sum(item => item.GetWeight());
                    float yCountWeight = yItems.Sum(item => item.GetWeight());
                    result = xCountWeight.CompareTo(yCountWeight);
                    break;
            }

            // alphabétique
            if (result == 0)
            { result = String.Compare(yName, xName); }

            return - result;
        }
    }

    public class ComparatorItemsQuality : IComparer<ItemData>
    {
        public int Compare(ItemData x, ItemData y)
        { return y.m_quality.CompareTo(x.m_quality); }
    }

	public class ComparatorItemsDurability : IComparer<ItemData>
	{
		public int Compare(ItemData x, ItemData y)
		{ return y.m_durability.CompareTo(x.m_durability); }
	}

	public class ComparatorListMode : IEqualityComparer<List<string>>
    {
        public bool Equals(List<string> x, List<string> y)
        {
            if (x.Count != y.Count)
            { return false; }

            for(int i = 0; i < x.Count; i++)
            {
                if (x[i] != y[i])
                { return false; }
            }

            return true;
        }

        public int GetHashCode(List<string> obj)
        { return obj.GetHashCode(); }
    }

    public class ComparatorListItemsPos : IComparer<ItemData>
    {
        public int Compare(ItemData a, ItemData b)
        {
            Vector2i aPos = a.m_gridPos;
            Vector2i bPos = b.m_gridPos;

            if (aPos.y < bPos.y)
            { return -1; }
            else if (aPos.y > bPos.y)
            { return 1; }


            if (aPos.x < bPos.x)
            { return -1; }
            else if (aPos.x > bPos.x)
            { return 1; }

            return 0;
        }
    }
}
