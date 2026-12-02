using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer.HoldemLogic
{

	public class HandRandom : Random
	{
		public HandRandom()
		{
		}

		public HandRandom(int seed)
			:base(seed)
		{
		}

		public int GetInt(int max)
		{
			return base.Next(0, max);
		}

		public int GetInt(int min, int max)
		{
			if (min >= max)
				return min;
			return base.Next(min, max);
		}

		public long GetLong(long min, long max)
		{
			if (min >= max)
				return min;

			if (min <= int.MaxValue && max <= int.MaxValue)
				return GetInt((int)min, (int)max);

			return (long)GetFloat((float)min, (float)max);
		}

		public float GetFloat(float min, float max)
		{
			if (min >= max)
				return min;
			return min + (max - min) * (float)base.NextDouble();
		}

		/// <summary>
		/// 백분율 확률 테스트
		/// </summary>
		public bool ProbTestWithPercent(int percent)
		{
			return (percent >= 100) ? true : (percent > GetInt(100));
		}

		/// <summary>
		/// 만분율 확률 테스트
		/// </summary>
		public bool ProbTestWithPertth(int pertth)
		{
			return (pertth >= 10000) ? true : (pertth > GetInt(10000));
		}

		/// <summary>
		/// 커스텀 확률 테스트
		/// </summary>
		public bool Prob(int testVal, int maxDiceVal)
		{
			return (testVal >= maxDiceVal) ? true : (testVal > GetInt(maxDiceVal));
		}
	}

}
