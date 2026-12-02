using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Engine.Framework
{
	public class Recycler
	{
		public interface IRecyclable
		{
			int Id { get; }
			void Restore();
			void Empty();
		}

		protected ConcurrentDictionary<int, IRecyclable> trashes = new ConcurrentDictionary<int, IRecyclable>();
		protected ConcurrentQueue<IRecyclable> lines = new ConcurrentQueue<IRecyclable>();
		public void Add(IRecyclable value)
		{
			trashes.TryAdd(value.Id, value);
			lines.Enqueue(value);
		}

		public void Remove(IRecyclable recycle)
		{
			trashes.TryGetValue(recycle.Id, out IRecyclable trash);
			trash?.Empty();
		}

		public void Remove(int id)
		{
			trashes.TryGetValue(id, out IRecyclable trash);
			trash?.Empty();
		}


		public void Update()
		{
			if (lines.Count < 10) { return; }
			if (lines.TryDequeue(out IRecyclable trash))
			{
				if (trashes.TryRemove(trash.Id, out trash) == true)
				{
					trash.Empty();
				}
			}
		}

		public IRecyclable Restore(int id)
		{
			if (trashes.TryRemove(id, out IRecyclable trash) == true)
			{
				trash.Restore();
				return trash;
			}
			return null;
		}
	}
}
