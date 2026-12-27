using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class HashSetExtension
{
    public static bool IsNullOrEmpty<T>(this HashSet<T> hashSet)
    {
        return hashSet == null || hashSet.Count == 0;
    }
}
