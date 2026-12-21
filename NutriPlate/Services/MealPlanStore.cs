using NutriPlate.Models;
using Supabase.Postgrest;
using System.Globalization;

namespace NutriPlate.Services;

public sealed class MealPlanStore(Supabase.Client client)
{
    public async Task<DailyMealPlan?> LoadLatestAsync(string owner, CancellationToken token)
    {
        var result = await client.From<DailyMealPlanRow>().Where(p => p.UserId == owner)
            .Order("date", Constants.Ordering.Descending).Limit(1).Get(token);
        var row = result.Models.SingleOrDefault();
        return row == null ? null : new DailyMealPlan(row.Date, row.Meals, row.Targets) { Id = row.Id };
    }

    public async Task<DailyMealPlan> SaveAsync(string owner, DailyMealPlan plan, CancellationToken token)
    {
        var meals = plan.Meals.ToArray();
        var targets = plan.Targets.ToArray();

        var dateKey = plan.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var existing = await client.From<DailyMealPlanRow>()
            .Filter("user_id", Constants.Operator.Equals, owner)
            .Filter("date", Constants.Operator.Equals, dateKey)
            .Single(token);

        if (existing == null)
        {
            var row = new DailyMealPlanRow
            {
                UserId = owner,
                Date = plan.Date,
                Meals = meals,
                Targets = targets
            };

            var inserted = await client.From<DailyMealPlanRow>()
                .Insert(row, new QueryOptions { Returning = QueryOptions.ReturnType.Representation }, token);

            var saved = inserted.Models.SingleOrDefault()
                ?? throw new InvalidOperationException("Supabase did not confirm the saved plan.");

            return plan with { Id = saved.Id };
        }

        await client.From<DailyMealPlanRow>()
            .Where(p => p.Id == existing.Id)
            .Set(p => p.Meals, meals)
            .Set(p => p.Targets, targets)
            .Update(cancellationToken: token);

        return plan with { Id = existing.Id };
    }
}
