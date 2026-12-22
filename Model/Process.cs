using System.ComponentModel.DataAnnotations;

namespace Akycha.Model;

public class Process
{
    [Key] public int Id { get; set; }
    public int FacilityId { get; set; }
    public int? RecipeId { get; set; }

    public float QuantityMachines { get; set; }
    public int PowerShards { get; set; }
    public bool IsAmplified { get; set; }

    public required Facility Facility { get; set; }
    public Recipe? Recipe { get; set; }

    public double CalculatePowerUsage()
    {
        if (Recipe?.Machine is null)
        {
            return 0.0;
        }

        var nonUnderclockedMachines = (int)Math.Floor(QuantityMachines);
        if (nonUnderclockedMachines <= 0)
        {
            return 0.0;
        }

        // spread shards as evenly as possible
        var machineShards = new int[nonUnderclockedMachines];
        for (var shard = 0; shard < PowerShards; shard++)
        {
            machineShards[shard % nonUnderclockedMachines]++;
        }

        var machinePower = machineShards.Select(s => Recipe.Machine.CalculateUsage(100 + s * 50));

        var totalPower = machinePower.Sum();
        if (IsAmplified)
        {
            totalPower *= 4.0;
        }

        return Math.Round(totalPower, 1);
    }
}