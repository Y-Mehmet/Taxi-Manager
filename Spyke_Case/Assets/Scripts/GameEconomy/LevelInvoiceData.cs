[System.Serializable]
public class LevelInvoiceData
{
    public int level,completedPassengers,crashCount,uberPickupCount,boosterCost;
    public int reward,perfect,factoryBonus,extra;
    public string prize;
    public bool paid,doubled,continued,startShield,usedVideo,offered;
    public int CalculateTotalIncome()=>reward+factoryBonus+perfect+extra;
    public int CalculateNetEarnings()=>CalculateTotalIncome();
    public void OnPassengerCompleted()=>completedPassengers++;
    public void OnCrashOccurred()=>crashCount++;
    public void OnUberPickup()=>uberPickupCount++;
    public void OnBoosterUsed(int cost)=>boosterCost+=cost;
}