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

        if (QuantityMachines <= 0)
        {
            return 0.0;
        }

        // a fractional quantity represents one additional, underclocked machine
        var fullMachines = (int)Math.Floor(QuantityMachines);
        var clockSpeeds = Enumerable.Repeat(100.0, fullMachines).ToList();
        var remainder = QuantityMachines - fullMachines;
        if (remainder > 0)
        {
            clockSpeeds.Add(remainder * 100.0);
        }

        // spread shards evenly across full machines, using the underclocked one only if there are no others
        var shardableMachines = Math.Max(fullMachines, 1);
        for (var shard = 0; shard < PowerShards; shard++)
        {
            clockSpeeds[shard % shardableMachines] += 50.0;
        }

        var totalPower = clockSpeeds.Sum(Recipe.Machine.CalculateUsage);
        if (IsAmplified)
        {
            totalPower *= 4.0;
        }

        return Math.Round(totalPower, 1);
    }
}