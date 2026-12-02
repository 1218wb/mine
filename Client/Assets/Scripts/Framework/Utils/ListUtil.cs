using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;
using System.Linq;

public static class ListUtil
{
	public static int CountIf<T>(this List<T> source, Predicate<T> match)
	{
		return source.FindAll(match).Count;
	}

	public static void Shuffle<T>(this IList<T> source, System.Random rand = null)
	{
		if (rand == null)
			rand = new System.Random();
		for (var i = 0; i < source.Count; i++)
			source.Swap(i, rand.Next(i, source.Count));
	}
	public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source)
	{
		if (source == null)
		{
			throw new ArgumentNullException();
		}

		var array = source.ToArray();
		var n = array.Length;
		for (var i = 0; i < n; i++)
		{
			// Exchange a[i] with random element in a[i..n-1]
			var r = i + GameRandom.GetInt(0, n - i);
			var temp = array[i];
			array[i] = array[r];
			array[r] = temp;
		}

		return array;
	}

	public static void Swap<T>(this IList<T> source, int i, int j)
	{
		var temp = source[i];
		source[i] = source[j];
		source[j] = temp;
	}

	public static void Resize<T>(this IList<T> source, int newSize)
	{
		if (source.Count > newSize)
		{
			for (int i = source.Count - 1; i >= newSize; i--)
				source.RemoveAt(i);
		}
		else if (source.Count < newSize)
		{
			for (int i = source.Count; i < newSize; i++)
				source.Add(default(T));
		}
	}

	public static List<T> Distinct<T>(this IList<T> source)
	{
		if (source == null)
			return null;
		List<T> uniques = new List<T>();
		foreach (T item in source)
		{
			if (!uniques.Contains(item))
				uniques.Add(item);
		}
		return uniques;
	}

	public static bool IsNullOrEmpty<T>(this IList<T> source)
	{
		return source == null || source.Count == 0;
	}

	public static void Fill<T>(this IList<T> source, T val)
	{
		for (int i = 0; i < source.Count; i++)
		{
			source[i] = val;
		}
	}

}