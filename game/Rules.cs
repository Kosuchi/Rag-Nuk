using System;
using System.Collections.Generic;

public sealed class TurnResult
{
    public int DmgToP1;
    public int DmgToP2;
    public int HealP1;
    public int HealP2;
    public int MeterP1;
    public int MeterP2;
    public int BuffP1;
    public int BuffP2;
    public int EquipP1;
    public int EquipP2;
    public int EquipRoundsP1;
    public int EquipRoundsP2;
    public string Verdict = "";
}

// Both fighters reveal one card. Higher speed strikes first. A hit that would
// finish the round cancels the counter. Guards soak damage, dodges cause whiffs.
// Attack damage is rolled from the card's range, then the fighter's bonus is added.
public static class DuelRules
{
    public static TurnResult Resolve(CardDef a, CardDef b, int hp1, int hp2, int bonus1, int bonus2)
    {
        var result = new TurnResult();

        if (a.Kind == CardKind.Heal)
        {
            result.HealP1 = a.Heal;
            result.MeterP1 += 4;
        }
        if (b.Kind == CardKind.Heal)
        {
            result.HealP2 = b.Heal;
            result.MeterP2 += 4;
        }

        if (a.Kind == CardKind.Buff)
        {
            result.BuffP1 = a.Buff;
            result.MeterP1 += a.MeterGain;
        }
        if (b.Kind == CardKind.Buff)
        {
            result.BuffP2 = b.Buff;
            result.MeterP2 += b.MeterGain;
        }

        if (a.Kind == CardKind.Equip)
        {
            result.EquipP1 = a.EquipBonus;
            result.EquipRoundsP1 = Random.Shared.Next(a.EquipMin, a.EquipMax + 1);
            result.MeterP1 += a.MeterGain;
        }
        if (b.Kind == CardKind.Equip)
        {
            result.EquipP2 = b.EquipBonus;
            result.EquipRoundsP2 = Random.Shared.Next(b.EquipMin, b.EquipMax + 1);
            result.MeterP2 += b.MeterGain;
        }

        var aAttacks = a.Kind == CardKind.Attack;
        var bAttacks = b.Kind == CardKind.Attack;
        var aDodged = b.Kind == CardKind.Dodge && aAttacks;
        var bDodged = a.Kind == CardKind.Dodge && bAttacks;

        var aRoll = aAttacks ? Roll(a) + bonus1 : 0;
        var bRoll = bAttacks ? Roll(b) + bonus2 : 0;

        var aDamage = aAttacks && !aDodged ? Math.Max(0, aRoll - (b.Kind == CardKind.Guard ? b.Guard : 0)) : 0;
        var bDamage = bAttacks && !bDodged ? Math.Max(0, bRoll - (a.Kind == CardKind.Guard ? a.Guard : 0)) : 0;

        var bothTrade = aAttacks && bAttacks && !aDodged && !bDodged;

        if (bothTrade && a.Speed != b.Speed)
        {
            if (a.Speed > b.Speed)
            {
                result.DmgToP2 = aDamage;
                if (hp2 - aDamage > 0) result.DmgToP1 = bDamage;
            }
            else
            {
                result.DmgToP1 = bDamage;
                if (hp1 - bDamage > 0) result.DmgToP2 = aDamage;
            }
        }
        else
        {
            result.DmgToP2 = aDamage;
            result.DmgToP1 = bDamage;
        }

        // meter for guards, dodges, landed blows and damage taken
        if (a.Kind == CardKind.Guard) result.MeterP1 += a.MeterGain;
        if (b.Kind == CardKind.Guard) result.MeterP2 += b.MeterGain;
        if (a.Kind == CardKind.Dodge) result.MeterP1 += a.MeterGain;
        if (b.Kind == CardKind.Dodge) result.MeterP2 += b.MeterGain;
        if (result.DmgToP2 > 0) result.MeterP1 += 6 + result.DmgToP2 / 2;
        if (result.DmgToP1 > 0) result.MeterP2 += 6 + result.DmgToP1 / 2;
        if (result.DmgToP1 > 0) result.MeterP1 += 8;
        if (result.DmgToP2 > 0) result.MeterP2 += 8;

        result.Verdict = BuildVerdict(a, b, result, aDodged, bDodged);
        return result;
    }

    private static int Roll(CardDef card)
    {
        var low = Math.Min(card.DamageMin, card.DamageMax);
        var high = Math.Max(card.DamageMin, card.DamageMax);
        return Random.Shared.Next(low, high + 1);
    }

    private static string BuildVerdict(CardDef a, CardDef b, TurnResult result, bool aDodged, bool bDodged)
    {
        if (a.Kind == CardKind.Guard && b.Kind == CardKind.Guard)
            return "GUARD MEETS GUARD — nothing lands";

        var parts = new List<string>();

        if (a.Kind == CardKind.Heal) parts.Add("P1 drinks deep (+" + a.Heal + ")");
        if (b.Kind == CardKind.Heal) parts.Add("P2 drinks deep (+" + b.Heal + ")");

        if (a.Kind == CardKind.Buff) parts.Add("P1 winds up (+" + a.Buff + " DMG)");
        if (b.Kind == CardKind.Buff) parts.Add("P2 winds up (+" + b.Buff + " DMG)");

        if (a.Kind == CardKind.Equip) parts.Add("P1 swings the " + a.Name.ToUpper() + " (+" + a.EquipBonus + " for " + result.EquipRoundsP1 + ")");
        if (b.Kind == CardKind.Equip) parts.Add("P2 swings the " + b.Name.ToUpper() + " (+" + b.EquipBonus + " for " + result.EquipRoundsP2 + ")");

        if (aDodged) parts.Add("P1 slips past the " + b.Name.ToUpper());
        else if (bDodged) parts.Add("P2 slips past the " + a.Name.ToUpper());

        if (result.DmgToP2 > 0) parts.Add("P1 " + a.Name.ToUpper() + " for " + result.DmgToP2);
        else if (a.Kind == CardKind.Attack && !aDodged) parts.Add("P2 blocks the " + a.Name.ToUpper());

        if (result.DmgToP1 > 0) parts.Add("P2 " + b.Name.ToUpper() + " for " + result.DmgToP1);
        else if (b.Kind == CardKind.Attack && !bDodged) parts.Add("P1 blocks the " + b.Name.ToUpper());

        if (result.DmgToP1 > 0 && result.DmgToP2 > 0) parts.Insert(0, "TRADE!");

        return parts.Count == 0 ? "A tense stand-off" : string.Join(" · ", parts);
    }
}
