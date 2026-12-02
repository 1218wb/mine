using Google.Protobuf.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public static class RepeatedFieldExtentions
{
	public static int CountIf<T>(this RepeatedField<T> source, Predicate<T> match)
	{
		int cnt = 0;
		foreach (T field in source)
			if (match(field))
				cnt++;
		return cnt;
	}

	public static T Find<T>(this RepeatedField<T> source, Predicate<T> match)
	{
		foreach (var field in source)
			if (match(field))
				return field;
		return default(T);
	}

	public static int FindIndex<T>(this RepeatedField<T> source, Predicate<T> match)
	{
		for (int i = 0; i < source.Count; i++)
		{
			if (match(source[i]))
				return i;
		}
		return -1;
	}

	public static T[] ToArray<T>(this RepeatedField<T> source)
	{
		T[] array = new T[source.Count];
		for (int i = 0; i < source.Count; i++)
			array[i] = source[i];
		return array;
	}

	public static void RemoveAll<T>(this RepeatedField<T> source, Predicate<T> match)
	{
		for (int i = source.Count-1; i >= 0; --i)
		{
			if (match(source[i]))
				source.RemoveAt(i);
		}
	}
}
