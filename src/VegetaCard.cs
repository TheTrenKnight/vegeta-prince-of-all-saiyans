// VegetaCard: Parent class of every Vegeta card: its pool (VegetaCardPool), its picture paths, and the Ego keyword shown on cards
// that have it.

using System;
using System.Collections.Generic;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Exceptions;
using VegetaMod.VegetaCode.Characters;
using VegetaMod.VegetaCode.Patches;

namespace VegetaMod.VegetaCode.Cards;

[Pool(typeof(VegetaCardPool))]
public abstract class VegetaCard : CustomCardModel
{

	protected override bool IsPlayable => base.IsPlayable;

	public override IEnumerable<CardKeyword> CanonicalKeywords
	{
		get
		{
			IEnumerable<CardKeyword> keywords;
			try
			{
				keywords = base.CanonicalKeywords;
			}
			catch (CanonicalModelException)
			{
				keywords = Array.Empty<CardKeyword>();
			}
			catch (MutableModelException)
			{
				keywords = Array.Empty<CardKeyword>();
			}
			return VegetaBasics.WithBlutz(this, keywords);
		}
	}

	public override string CustomPortraitPath => VegetaBasics.BigPortrait(this);

	public override string PortraitPath => VegetaBasics.CardPortrait(this);

	public override string BetaPortraitPath => PortraitPath;

	protected VegetaCard(int cost, CardType type, CardRarity rarity, TargetType target)
		: base(cost, type, rarity, target)
	{
	}
}
