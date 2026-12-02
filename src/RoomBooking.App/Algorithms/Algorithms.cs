namespace RoomBooking.App.Algorithms;

public static class SearchAlgorithms
{
    public static List<T> LinearSearch<T>(IReadOnlyList<T> items, Func<T, bool> predicate)
    {
        var matches = new List<T>();
        for (int i = 0; i < items.Count; i++)
        {
            if (predicate(items[i]))
            {
                matches.Add(items[i]);
            }
        }

        return matches;
    }

    // The list must already be ordered by the same key and comparer.
    public static int BinarySearch<T, TKey>(IReadOnlyList<T> sortedItems, TKey key,
        Func<T, TKey> keySelector, IComparer<TKey> comparer)
    {
        int low = 0;
        int high = sortedItems.Count - 1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            int result = comparer.Compare(keySelector(sortedItems[mid]), key);

            if (result == 0)
            {
                return mid;
            }

            if (result < 0)
            {
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        return -1;
    }
}

public static class SortAlgorithms
{
    public static void InsertionSort<T>(IList<T> items, IComparer<T> comparer)
    {
        for (int i = 1; i < items.Count; i++)
        {
            T current = items[i];
            int j = i - 1;

            while (j >= 0 && comparer.Compare(items[j], current) > 0)
            {
                items[j + 1] = items[j];
                j--;
            }

            items[j + 1] = current;
        }
    }

    public static List<T> Sorted<T>(IEnumerable<T> items, IComparer<T> comparer)
    {
        var copy = items.ToList();
        InsertionSort(copy, comparer);
        return copy;
    }
}
