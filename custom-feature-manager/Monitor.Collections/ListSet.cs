using System.Collections;
using System.Collections.Generic;

namespace Monitor.Collections;

public class ListSet<T> : IEnumerable<T>, IEnumerable
{
	private readonly List<T> list = new List<T>();

	public int Count => list.Count;

	public bool Add(T item)
	{
		if (list.Contains(item))
		{
			return false;
		}
		list.Add(item);
		return true;
	}

	public bool Remove(T item)
	{
		if (!list.Contains(item))
		{
			return false;
		}
		list.Remove(item);
		return true;
	}

	public bool Contains(T item)
	{
		return list.Contains(item);
	}

	public T[] ToArray()
	{
		return list.ToArray();
	}

	public IEnumerator<T> GetEnumerator()
	{
		return list.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return list.GetEnumerator();
	}
}
