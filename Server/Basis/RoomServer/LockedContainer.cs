using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RoomServer
{
    public class LockedContainer<TKey, TVal>
    {
        private ReaderWriterLockSlim cacheLock = new ReaderWriterLockSlim();
        private Dictionary<TKey, TVal> innerCache = new Dictionary<TKey, TVal>();

        public int Count
        { get { return innerCache.Count; } }

        public TVal Find(TKey key)
        {
            cacheLock.EnterReadLock();
            try
            {
                TVal result = default(TVal);
                innerCache.TryGetValue(key, out result);
                return result;
            }
            finally
            {
                cacheLock.ExitReadLock();
            }
        }

		public TVal Find(Predicate<TVal> predicate)
		{
			cacheLock.EnterReadLock();
			try
			{
				foreach(var keyVal in innerCache)
				{
					if (predicate(keyVal.Value))
						return keyVal.Value;
				}
				return default(TVal);
			}
			finally
			{
				cacheLock.ExitReadLock();
			}
		}

		public TVal Read(TKey key)
        {
            cacheLock.EnterReadLock();
            try
            {
                return innerCache[key];
            }
            finally
            {
                cacheLock.ExitReadLock();
            }
        }

        public void Add(TKey key, TVal value)
        {
            cacheLock.EnterWriteLock();
            try
            {
                innerCache.Add(key, value);
            }
            finally
            {
                cacheLock.ExitWriteLock();
            }
        }

        public bool AddWithTimeout(TKey key, TVal value, int timeout)
        {
            if (cacheLock.TryEnterWriteLock(timeout))
            {
                try
                {
                    innerCache.Add(key, value);
                }
                finally
                {
                    cacheLock.ExitWriteLock();
                }
                return true;
            }
            else
            {
                return false;
            }
        }

        public AddOrUpdateStatus AddOrUpdate(TKey key, TVal value)
        {
            cacheLock.EnterUpgradeableReadLock();
            try
            {
                TVal result = default(TVal);
                if (innerCache.TryGetValue(key, out result))
                {
                    //if (result == value)
                    //{
                    //    return AddOrUpdateStatus.Unchanged;
                    //}
                    //else
                    {
                        cacheLock.EnterWriteLock();
                        try
                        {
                            innerCache[key] = value;
                        }
                        finally
                        {
                            cacheLock.ExitWriteLock();
                        }
                        return AddOrUpdateStatus.Updated;
                    }
                }
                else
                {
                    cacheLock.EnterWriteLock();
                    try
                    {
                        innerCache.Add(key, value);
                    }
                    finally
                    {
                        cacheLock.ExitWriteLock();
                    }
                    return AddOrUpdateStatus.Added;
                }
            }
            finally
            {
                cacheLock.ExitUpgradeableReadLock();
            }
        }

        public void Delete(TKey key)
        {
            cacheLock.EnterWriteLock();
            try
            {
                innerCache.Remove(key);
            }
            finally
            {
                cacheLock.ExitWriteLock();
            }
        }

        public enum AddOrUpdateStatus
        {
            Added,
            Updated,
            Unchanged
        };

        ~LockedContainer()
        {
            if (cacheLock != null) cacheLock.Dispose();
        }
    }
}
