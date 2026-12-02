using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.View.GUI
{
	public class MoneySliderUtil
	{
		static long[] powsOf10;

		static MoneySliderUtil()
		{
			powsOf10 = new long[19];
			long val = 1;
			for (int i = 0; i < 19; i++, val *= 10)
				powsOf10[i] = val;
		}

		// 슬라이더의 눈금 금액을 결정
		public static string DetermineSliderGradationLabel(List<long> snapList, float percent, long bb)
		{
			long money = 0;
			if (percent >= 1.0f)
				money = snapList[snapList.Count - 1];
			else
			{
				// 0 ~ 10이라면 snapList Count-1는 10, fIndex = [0 ~ 9.99], index는 [0~9]
				float fIndex = percent * (snapList.Count - 1);
				int index = (int)fIndex;
				float mod = fIndex - index;
				money = (long)((double)snapList[index] * (1 - mod) + (double)snapList[index + 1] * mod);
			}

			long basis = FloorToPowOf10(bb);

			return (money - (money % basis)).ToMoneyStringKMBT();
		}

		//슬라이더의 스냅 목록을 빌드
		public static List<long> BuildSnapList(long bb, long min, long max, bool useAbsoluteVal = false)
		{
			List<long> values = new List<long>();
			values.Add(min);

			// 10의 승수로 round (ex: 200 => 100, 900 => 100, 1200 => 1000)
			long bbPow = FloorToPowOf10(bb);

			long level = bbPow; // 10, 100, 1000, ..
			long nextLevel = level * 10;
			long inc = level;

			long val = min;
			long mod = min % level;
			// 나머지가 존재하면 간격 추가
			if (mod != 0)
			{
				values.Add(min);
				min = min - mod + inc;
			}
			// 헷갈리니 이제 상대값으로만 계산한다.

			long ofs = 0;
			long max2 = max;

			if (!useAbsoluteVal)
			{
				ofs = min;
				max2 = max - min;
				val = 0;
			}

			// 첫 스텝는 inc값만큼 증가
			// 
			while (true)
			{
				while (val < nextLevel && val < max2)
				{
					// inc만큼씩 증가한다. 단, 바로 전 추가했던 값이 inc의 배수가 아니면 '2,5 정렬'을 위한 값 삽입
					mod = values[values.Count - 1] % inc;
					if (mod == 0)
						val += inc;
					else
						val += inc - mod;

					if (val >= max2) // 추가할 값이 최대값 이상이면 중단
						break;
					values.Add(val + ofs); // 그렇지 않으면 다음 10승 레벨에 도달할 때까지 계속 추가
				}

				if (val >= max2) // 추가할 값이 최대값 이상이면 중단
					break;

				// 다음 레벨에서의 증가분 결정
				if (max2 - val < 2 * nextLevel) // 다음 레벨의 두배보다 적으면 증가분이 2배만
					inc = nextLevel / 5;
				else
					inc = nextLevel / 2;

				// 다음 레벨로 이동
				level = nextLevel;
				nextLevel *= 10;
			}

			values.Add(max2 + ofs);

			return values;
		}
		


		public static long FloorToPowOf10(long val)
		{
			if (val <= 0)
				ExceptionUtil.Throw("Logic error.");

			for (int i = 1; i < powsOf10.Length; i++)
				if (powsOf10[i] > val)
					return powsOf10[i-1];
			return powsOf10[powsOf10.Length - 1];
		}

		// 입력: 0~1, 출력: snap11개인 경우, 0 ~ 10
		public static int SliderValueToSnapIndex(List<long> snapList, float val)
		{
			return (val >= 1f) ? (snapList.Count - 1) : (int)System.Math.Round((snapList.Count - 1) * val);
		}
		public static long SliderValueToMoney(List<long> snapList, float val)
		{
			int idx = SliderValueToSnapIndex(snapList, val);
			return snapList[idx];
		}
		// 입력: snap이 11개인 경우 0~10, 출력 0 ~ 1
		public static float SnapIndexToSliderValue(List<long> snapList, int idx)
		{
			return (float)idx / (snapList.Count - 1);
		}

		public static float MoneyToSliderValue(List<long> snapList, long money)
		{
			return (float)snapList.IndexOf(money) / snapList.Count;
		}
	}
}
