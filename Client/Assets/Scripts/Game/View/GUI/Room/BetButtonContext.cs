using HoldemLogic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public enum BetButtonType
{
	X2,
	X4,
	AllIn,
	None = -1,
}

public class BetButtonInfo
{
	public BetButtonType Type;
	public string Label;
	public long Amount;
}

public class BetButtonContext
{
	public HandActionTypes actionType;
	public List<BetButtonInfo> Infoes = new List<BetButtonInfo>();
	public long MinBet;
	public long MaxBet;
	public bool showBetSlider;
}