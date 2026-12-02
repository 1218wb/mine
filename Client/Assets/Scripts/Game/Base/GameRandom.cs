using System;
using System.Collections;

public class GameRandom
{
	public static Random _random;

	static GameRandom()
	{
		Init(TimeEx.fixedTickCnt);
	}
	public static void Init(int seed)
	{
		_random = new Random(seed);
	}

	public static int GetInt(int max)
	{
		return _random.Next(0, max);
	}

	public static int GetInt(int min, int max)
	{
		if (min >= max)
			return min;
		return _random.Next(min, max);
	}

	public static long GetLong(long min, long max)
	{
		if (min >= max)
			return min;

		if (min <= int.MaxValue && max <= int.MaxValue)
			return GetInt((int)min, (int)max);

		return (long)GetFloat((float)min, (float)max);
	}

	public static float GetFloat(float min, float max)
	{
		if (min >= max)
			return min;
		return min + (max - min) * (float)_random.NextDouble();
	}

	/// <summary>
	/// 백분율 확률 테스트
	/// </summary>
	public static bool ProbTestWithPercent(int percent)
	{
		return (percent >= 100) ? true : (percent > GetInt(100));
	}

	/// <summary>
	/// 만분율 확률 테스트
	/// </summary>
	public static bool ProbTestWithPertth(int pertth)
	{
		return (pertth >= 10000) ? true : (pertth > GetInt(10000));
	}

	/// <summary>
	/// 커스텀 확률 테스트
	/// </summary>
	public static bool Prob(int testVal, int maxDiceVal)
	{
		return (testVal >= maxDiceVal) ? true : (testVal > GetInt(maxDiceVal));
	}
}
