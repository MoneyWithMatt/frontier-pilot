namespace FrontierAirportBuilder.Core;

public static class PilotTips
{
    public static EconomyWorld Apply(EconomyWorld w)
    {
        foreach(var salary in w.FinancialLedger.Where(t=>t.Wage is {TipRate:>0}).ToArray())
        {
            var id=EconomyIds.Derive("tip-",salary.Id);if(w.FinancialLedger.Any(t=>t.Id==id))continue;
            var amount=decimal.Round(salary.Amount*salary.Wage!.TipRate,2,MidpointRounding.AwayFromZero);
            if(amount>0)w=PlayerCompanyKernel.Entry(w,id,FinancialTransactionKind.SafariTip,salary.Id,salary.FromEntityId,salary.ToEntityId,amount,salary.OccurredUtc);
        }
        return w;
    }
    public static void Validate(EconomyWorld w,FinancialTransaction t)
    {
        var salary=w.FinancialLedger.SingleOrDefault(x=>x.Id==t.EvidenceId);
        if(salary?.Wage is not {TipRate:>0} wage||t.Id!=EconomyIds.Derive("tip-",salary.Id)||t.Amount!=decimal.Round(salary.Amount*wage.TipRate,2,MidpointRounding.AwayFromZero)||t.FromEntityId!=salary.FromEntityId||t.ToEntityId!=salary.ToEntityId||t.OccurredUtc!=salary.OccurredUtc||t.JobId is not null)
            throw new InvalidDataException("Tip lacks its once-only qualified salary receipt.");
    }
}
