
using MarsarahForgeOfPotential.Database;

namespace MarsarahForgeOfPotential.Models
{
	internal abstract class EnchantmentDefinition
	{
		public string Id { get; }
		public string DisplayName { get; }
		public BiomeTier MinimumBiome { get; }

		protected EnchantmentDefinition(string id, string displayName, BiomeTier minimumBiome)
		{
			Id = id;
			DisplayName = displayName;
			MinimumBiome = minimumBiome;
		}
	}

	internal sealed class ElementalSpecializationDefinition : EnchantmentDefinition
	{
		public HitData.DamageType Element { get; }

		public float ConversionFraction { get; }
		public float ConversionMultiplier { get; }

		public float ElementalFraction => ConversionFraction * ConversionMultiplier;
		public float BonusFraction => ConversionFraction * (ConversionMultiplier - 1f);

		public ElementalSpecializationDefinition(string id, string displayName, BiomeTier minimumBiome, HitData.DamageType element, float conversionFraction, float conversionMultiplier)
			: base(id, displayName, minimumBiome)
		{
			Element = element;
			ConversionFraction = conversionFraction;
			ConversionMultiplier = conversionMultiplier;
		}
	}
}
