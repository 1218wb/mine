using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer.HoldemLogic
{
	/// <summary>
	/// 룸(핸드) 난수.
	/// - 기본 생성자: 암호학적 난수(RNGCryptoServiceProvider) 기반. 셔플·AI 판단 모두 이것을 쓴다.
	///   (기존: System.Random(TickCount 시드)라 같은 ms에 만든 방은 같은 덱 순서가 나오고 시드 탐색으로 예측 가능했다.)
	/// - 시드 생성자: 개발·재현 테스트 전용(System.Random, 결정적). 라이브에서 쓰면 안 된다.
	/// System.Random을 상속하므로 HoldemHand.Hand.RandomHand(Random, ...) 같은 기존 호출부도 그대로 암호학적 난수를 쓴다.
	/// </summary>
	public class HandRandom : Random
	{
		// 룸은 단일 스레드에서 돌므로 인스턴스마다 하나씩 둔다.
		readonly RandomNumberGenerator _crypto;
		readonly byte[] _buf4 = new byte[4];
		readonly byte[] _buf8 = new byte[8];

		public bool IsCrypto { get { return _crypto != null; } }

		public HandRandom()
		{
			_crypto = new RNGCryptoServiceProvider();
		}

		/// <summary>개발·재현 테스트 전용 결정적 난수.</summary>
		public HandRandom(int seed)
			:base(seed)
		{
			_crypto = null;
		}

		uint nextUInt32()
		{
			_crypto.GetBytes(_buf4);
			return BitConverter.ToUInt32(_buf4, 0);
		}

		/// <summary>[0, range) 균등 정수. 거부 샘플링으로 모듈로 편향을 없앤다.</summary>
		uint uniform(uint range)
		{
			if (range <= 1)
				return 0;
			uint limit = uint.MaxValue - (uint.MaxValue % range); // limit 이상이면 다시 뽑는다.
			uint v;
			do { v = nextUInt32(); } while (v >= limit);
			return v % range;
		}

		protected override double Sample()
		{
			if (_crypto == null)
				return base.Sample();
			// 53비트 정밀도 [0,1)
			_crypto.GetBytes(_buf8);
			ulong v = BitConverter.ToUInt64(_buf8, 0) >> 11;
			return v * (1.0 / (1UL << 53));
		}

		public override double NextDouble()
		{
			return Sample();
		}

		public override int Next()
		{
			if (_crypto == null)
				return base.Next();
			return (int)uniform(int.MaxValue);
		}

		public override int Next(int maxValue)
		{
			if (_crypto == null)
				return base.Next(maxValue);
			if (maxValue < 0)
				throw new ArgumentOutOfRangeException("maxValue");
			return (int)uniform((uint)maxValue);
		}

		public override int Next(int minValue, int maxValue)
		{
			if (_crypto == null)
				return base.Next(minValue, maxValue);
			if (minValue > maxValue)
				throw new ArgumentOutOfRangeException("minValue");
			long range = (long)maxValue - minValue;
			if (range <= 0)
				return minValue;
			return (int)(minValue + uniform((uint)range));
		}

		public override void NextBytes(byte[] buffer)
		{
			if (_crypto == null)
			{
				base.NextBytes(buffer);
				return;
			}
			_crypto.GetBytes(buffer);
		}

		/// <summary>
		/// Fisher-Yates 셔플(뒤에서부터, j는 [0, i] 균등).
		/// </summary>
		public void Shuffle<T>(IList<T> list)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int j = Next(i + 1);
				T tmp = list[i];
				list[i] = list[j];
				list[j] = tmp;
			}
		}

		public int GetInt(int max)
		{
			return Next(0, max);
		}

		public int GetInt(int min, int max)
		{
			if (min >= max)
				return min;
			return Next(min, max);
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
			return min + (max - min) * (float)NextDouble();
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
